# Órbita Cursor Studio

Selector de cursores para Windows 11 en C# y WPF. Incluye temas verde y azul, vistas animadas, importación por lotes y aplicación del esquema al usuario actual. Versión experimental 0.1.0 sin firma. Windows puede bloquearla. Mantén las protecciones activadas.

## Uso

1. Elige **Importar paquetes** y selecciona un esquema de confianza o su carpeta superior. Si contiene Windows11 y Animados/Windows11, se prefieren los diseños V3 a sus versiones V2 del mismo nombre.
2. Selecciona un diseño y pulsa uno de los 15 iconos para ampliar la vista previa. Cada variante de color aparece como un paquete separado.
3. Guarda primero tu esquema personal en las propiedades del mouse. **Instalar y aplicar** escribe en HKCU\Control Panel\Cursors. **Restaurar** vuelve a los valores estándar de Windows, no recupera un esquema personalizado anterior.

No se distribuyen diseños. Cada carpeta debe contener estos nombres con extensión .cur o .ani, incluyendo la grafía histórica Unavailiable.

    Default Help Work Busy Cross IBeam Handwriting Unavailiable Vertical
    Horizontal Diagonal_1 Diagonal_2 Move Alternate Link

Admite el formato Órbita de imágenes PNG de hasta 256 px, ANI de velocidad uniforme con hasta 180 fotogramas y archivos de hasta 32 MB. Usa solo archivos de confianza. Las copias y preferencias se guardan en %LOCALAPPDATA%\OrbitaOSS. Restaura Windows antes de eliminar los archivos en uso.

## Compilación

En Windows de 64 bits con .NET Framework 4.8 y WPF, abre PowerShell en la raíz y ejecuta .\build.ps1. El resultado es Orbita.exe. El flujo Windows build verifica el arranque con --test sin instalar cursores. Para recorrer vistas previas usa Orbita.exe --test seguido de la ruta entre comillas de una carpeta con subcarpetas de esquemas. La prueba de arranque por sí sola no cubre la instalación.

## Code signing policy

No hay firma activa ni afiliación confirmada con SignPath. El propietario del repositorio mantiene el código, revisa las contribuciones externas y será responsable de aprobar cada firma. Las compilaciones para distribución deben proceder de GitHub Actions sobre código revisado. No se aceptan binarios externos para firma.

## Privacidad

La aplicación funciona localmente y no envía datos a otros sistemas. No incluye telemetría. La licencia MIT cubre el código de este repositorio. Los paquetes importados conservan sus propios derechos.
