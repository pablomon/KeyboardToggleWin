# TecladoToggle

App de bandeja del sistema para Windows 10/11 que bloquea y desbloquea **al instante** el teclado interno del portátil, sin reiniciar, mientras los teclados externos siguen funcionando.

Usa el driver de filtro [Interception](https://github.com/oblitum/Interception).

## Instalación (una sola vez)

1. Instala el **.NET 10 Desktop Runtime** (x64) si no lo tienes.
2. Copia la carpeta `publish` entera al portátil y ejecuta `TecladoToggle.exe`.
3. La primera vez te ofrecerá **instalar el driver Interception** (viene incluido). Acepta y **reinicia**.

## Uso

1. Ejecuta `TecladoToggle.exe` (pide permisos de administrador).
2. La primera vez te pedirá que **pulses una tecla del teclado integrado** para identificarlo.
   Debería salir algo que empiece por `ACPI\…`. Si sale `HID\VID_…`, has pulsado un teclado externo.
3. Para alternar: **doble clic** en el icono de la bandeja o **Ctrl+Alt+K** (desde el teclado externo).
   Verde = activo, rojo = bloqueado.

Al salir de la app, o si se cierra por cualquier motivo, el teclado interno vuelve a funcionar.

### Opciones del menú

- **Iniciar con Windows**: crea una tarea en el Programador de tareas que abre la app al iniciar sesión, con permisos de administrador y sin aviso de UAC.
- **Desactivar teclado al arrancar la app**: bloquea el teclado interno nada más abrirse la app. Combinado con la anterior, el teclado queda desactivado desde que inicias sesión.

## Desinstalar el driver

Desde el menú del icono: **Desinstalar driver Interception…**, y reiniciar.

## Licencia

El código de TecladoToggle se distribuye bajo licencia [MIT](LICENSE).

### Interception

Se incluye Interception v1.0.1 (`interception.dll`, `install-interception.exe`), gratuito para uso no comercial (LGPL 3.0, ver `LICENSE-LGPL-3.0.txt`). Para uso comercial hace falta licencia del autor.

## Compilar

```
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```
