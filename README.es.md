# AppLayout

[日本語](README.md) · [English](README.en.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [한국어](README.ko.md) · **Español** · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt.md)

AppLayout guarda la posición y el tamaño de las ventanas de Windows y restaura la disposición guardada. Es compatible con varios monitores y ventanas maximizadas.

Desde «Acerca de la app» puedes calificar la aplicación en Microsoft Store y solicitar funciones o informar de errores en GitHub.

## Descarga

[Descargar la última versión de GitHub Releases](https://github.com/nekomimiyks/AppLayout/releases/latest)

Ejecuta `AppLayout-Setup.exe` y abre AppLayout desde el menú Inicio. Guarda y restaura la configuración con un archivo JSON.
El instalador puede crear un acceso directo en el escritorio. Activa la búsqueda automática de actualizaciones en los ajustes para recibir avisos de nuevas versiones de GitHub. El botón de actualización inicia el instalador.

## Primeros pasos

1. Mueve y redimensiona la ventana que quieres guardar.
2. Activa su fila (**ON**) en AppLayout para guardar la disposición.
3. Pulsa **Aplicar disposición** para restaurar la posición guardada. Mantén **Activar disposiciones** encendido para que se restaure automáticamente.

Desactiva la fila (**OFF**) para eliminar su disposición guardada. Usa **Editar** para ajustar las coordenadas o la regla de identificación y pulsa **Abrir ajustes** para elegir el idioma.

Guarda disposiciones distintas para cada configuración de pantallas. Después de conectar o desconectar un monitor, espera a que se actualice la configuración, ordena las ventanas y activa las filas correspondientes. Al volver a la misma configuración, AppLayout selecciona sus disposiciones. La copia de seguridad incluye todas las configuraciones. Las disposiciones anteriores se asignan a la primera configuración detectada tras actualizar.

Al editar una disposición, escriba la ruta de inicio o elija un archivo EXE con Examinar. Si la ruta de la aplicación en ejecución es distinta, puede usar la ruta actual. Confirme para guardar. Al iniciar sesión, AppLayout coloca primero las ventanas abiertas. Unos 10 segundos después de la primera comprobación, inicia las aplicaciones registradas que aún falten.

Al iniciarse, AppLayout restaura una sola vez la posición y el tamaño de las ventanas registradas que están minimizadas. Para evitarlo, active «Mantener minimizadas» en la configuración. Las ventanas que minimice después permanecerán minimizadas.

## Cuadrícula

Organiza las aplicaciones en una cuadrícula de hasta 18 filas y 18 columnas. Al volver a abrir Cuadrícula después de reiniciar, verás las aplicaciones guardadas en cada monitor.

![Cuadrícula](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/es/split.png)

1. Abre Cuadrícula desde la ventana principal o la bandeja del sistema. Pulsa Ctrl + Alt + Z para abrirla con la aplicación activa seleccionada.
2. Elige el monitor, las filas a la izquierda y las columnas abajo. Dos filas y cuatro columnas crean ocho zonas.
3. Arrastra desde el interior de una celda hasta las contiguas para unirlas. Arrastra una aplicación de la lista a una zona para mover su ventana al instante.
4. Los divisores están bloqueados de forma predeterminada. Activa Mover divisores para ajustar el ancho y el alto con el ratón.
5. Selecciona una aplicación en la lista de la izquierda para resaltar su zona sin mover la ventana.
6. Para reducir una zona combinada, arrastra sobre las celdas que quieras conservar. En la imagen, arrastra el borde derecho del editor de código a la izquierda de la línea de puntos para conservar solo la celda izquierda.
7. Mueve la aplicación a otra zona o elige Desasignar. La zona vacía recuperará sus celdas originales y la aplicación seguirá registrada en la ventana principal.
8. Elige Colocar y guardar. Si ninguna aplicación está registrada, también puedes usar Colocar una vez. Ctrl + Z deshace el último cambio y Esc restaura la disposición original.

## Copia de seguridad y restauración

Abre la configuración en el PC anterior y guarda la copia en JSON. Copia el archivo al nuevo PC y selecciona **Restaurar desde una copia**. Revisa los monitores antes de reactivar la disposición automática.

## Capturas de pantalla

![Ventana principal en modo oscuro](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/es/main-dark.png)

![Ventana principal en modo claro](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/es/main-light.png)

![Ajustes y copia de seguridad](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/es/settings-backup.png)

En la esquina inferior derecha, selecciona Acerca de AppLayout para ver la versión en uso y los enlaces a las aplicaciones del desarrollador. Si no se puede abrir la aplicación Microsoft Store, se abre el navegador predeterminado.


## Compilar desde el código fuente

Ejecuta el siguiente comando en PowerShell para Windows. El compilador de .NET Framework de Windows genera `AppLayout.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## Licencia

[MIT License](LICENSE) · [Política de privacidad](docs/PRIVACY.md)
