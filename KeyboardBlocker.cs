using System.Runtime.InteropServices;
using System.Text;

namespace TecladoToggle;

/// <summary>
/// Bloquea las pulsaciones de un teclado concreto usando el driver de filtro Interception
/// (https://github.com/oblitum/Interception). Solo se interceptan los teclados que
/// coinciden con el hardware ID elegido: el resto nunca pasa por aquí, así que aunque
/// esta app fallara, los teclados externos siguen funcionando.
/// Si el proceso se cierra, Windows cierra el contexto y el driver deja de filtrar.
/// </summary>
public sealed class KeyboardBlocker : IDisposable
{
    private enum Mode { None, Block, Detect }

    private readonly Thread _thread;
    private readonly ManualResetEventSlim _initDone = new();
    private readonly AutoResetEvent _applied = new(false);
    private volatile bool _stop;
    private volatile bool _block;
    private volatile bool _detect;
    private volatile string? _targetHwid;
    private volatile int _targetCount;
    private string? _initError;
    private bool _driverMissing;

    /// <summary>Se dispara (en el hilo del filtro) con el hardware ID del teclado pulsado.</summary>
    public event Action<string>? Detected;

    public bool IsBlocked => _block;

    private KeyboardBlocker()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "Interception" };
    }

    /// <summary>Arranca el filtro. Devuelve null y un mensaje si el driver o la DLL no están.</summary>
    public static KeyboardBlocker? TryStart(string? targetHwid, out string? error, out bool driverMissing)
    {
        var b = new KeyboardBlocker { _targetHwid = targetHwid };
        b._thread.Start();
        b._initDone.Wait();
        error = b._initError;
        driverMissing = b._driverMissing;
        if (error is null) return b;
        b.Dispose();
        return null;
    }

    public void SetTarget(string hwid) { _targetHwid = hwid; WaitApplied(); }

    /// <summary>Activa o quita el bloqueo. Devuelve cuántos dispositivos coinciden con el objetivo.</summary>
    public int SetBlocked(bool block) { _block = block; WaitApplied(); return _targetCount; }

    public void StartDetect() => _detect = true;
    public void CancelDetect() => _detect = false;

    private void WaitApplied() => _applied.WaitOne(1000);

    private void Loop()
    {
        IntPtr ctx;
        try
        {
            ctx = Native.interception_create_context();
            if (ctx == IntPtr.Zero)
            {
                _driverMissing = true;
                _initError = "El driver Interception no está instalado (o falta reiniciar tras instalarlo).";
            }
        }
        catch (DllNotFoundException)
        {
            _initError = "No se encuentra interception.dll junto a TecladoToggle.exe.";
            ctx = IntPtr.Zero;
        }
        catch (BadImageFormatException)
        {
            _initError = "interception.dll no es de 64 bits. Usa la de la carpeta library\\x64.";
            ctx = IntPtr.Zero;
        }
        _initDone.Set();
        if (ctx == IntPtr.Zero) return;

        var stroke = new byte[32];
        var applied = (Mode)(-1);
        string? appliedHwid = null;
        var targets = new HashSet<int>();

        try
        {
            while (!_stop)
            {
                var mode = _detect ? Mode.Detect : _block ? Mode.Block : Mode.None;
                var hwid = _targetHwid;
                if (mode != applied || hwid != appliedHwid)
                {
                    targets.Clear();
                    if (hwid is not null)
                        for (var dev = 1; dev <= 10; dev++)
                            if (string.Equals(GetHardwareId(ctx, dev), hwid, StringComparison.OrdinalIgnoreCase))
                                targets.Add(dev);
                    _targetCount = targets.Count;

                    Native.Predicate pred = mode switch
                    {
                        Mode.Detect => dev => dev is >= 1 and <= 10 ? 1 : 0,          // todos los teclados
                        Mode.Block => dev => targets.Contains(dev) ? 1 : 0,          // solo el interno
                        _ => _ => 0,                                                 // nada
                    };
                    Native.interception_set_filter(ctx, pred, mode == Mode.None ? (ushort)0 : (ushort)0xFFFF);
                    GC.KeepAlive(pred);
                    applied = mode;
                    appliedHwid = hwid;
                    _applied.Set();
                }

                var device = Native.interception_wait_with_timeout(ctx, 150);
                if (device <= 0) continue;
                if (Native.interception_receive(ctx, device, stroke, 1) <= 0) continue;

                if (applied == Mode.Detect)
                {
                    _detect = false;
                    var id = GetHardwareId(ctx, device);
                    Native.interception_send(ctx, device, stroke, 1);
                    if (id is not null) Detected?.Invoke(id);
                }
                else if (applied == Mode.Block && targets.Contains(device))
                {
                    // Pulsación del teclado interno: se descarta.
                }
                else
                {
                    Native.interception_send(ctx, device, stroke, 1);
                }
            }
        }
        finally
        {
            Native.interception_set_filter(ctx, _ => 0, 0);
            Native.interception_destroy_context(ctx);
        }
    }

    private static string? GetHardwareId(IntPtr ctx, int device)
    {
        var buf = new byte[1024];
        var len = Native.interception_get_hardware_id(ctx, device, buf, (uint)buf.Length);
        if (len == 0) return null;
        // Lista multi-string UTF-16; nos quedamos con el primer ID.
        var all = Encoding.Unicode.GetString(buf, 0, (int)Math.Min(len, (uint)buf.Length));
        return all.Split('\0', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
    }

    public void Dispose()
    {
        _stop = true;
        if (_thread.IsAlive) _thread.Join(1000);
    }

    private static class Native
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int Predicate(int device);

        private const string Dll = "interception.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr interception_create_context();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void interception_destroy_context(IntPtr context);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void interception_set_filter(IntPtr context, Predicate predicate, ushort filter);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int interception_wait_with_timeout(IntPtr context, uint milliseconds);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int interception_receive(IntPtr context, int device, byte[] stroke, uint nstroke);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int interception_send(IntPtr context, int device, byte[] stroke, uint nstroke);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint interception_get_hardware_id(IntPtr context, int device, byte[] buffer, uint size);
    }
}
