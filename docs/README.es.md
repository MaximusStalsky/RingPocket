# RingPocket

[English](../README.md) · [Русский](README.ru.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Deutsch](README.de.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

RingPocket organiza accesos directos en grupos radiales en el escritorio de Windows 11 x64. Mantén pulsado el centro, apunta a una aplicación y suelta para iniciarla. Los grupos pueden estar en distintos monitores.

## Instalación y uso

Descarga la [última versión](https://github.com/MaximusStalsky/RingPocket/releases/latest). Ejecuta Setup EXE para instalar para el usuario actual, o extrae el ZIP y abre `RingPocket.exe` desde el Explorador. Haz doble clic en RP en el área de notificación para mostrar los grupos o crear el primero. El instalador añade un comando al menú contextual del escritorio bajo «Mostrar más opciones». Arrastra un acceso `.lnk` o `.url` al centro. Mantén pulsado el centro, apunta al icono y suelta; vuelve al centro o pulsa Esc para cancelar.

La aplicación y el instalador admiten inglés, ruso, español, portugués de Brasil, alemán, chino simplificado y japonés. La primera pantalla usa inglés por defecto. Cambia el idioma de la aplicación en **Configuración → Idioma** sin reiniciarla.

Ctrl + arrastrar el centro mueve un grupo entre monitores. El menú contextual permite cambiar nombre, diseño e icono PNG/ICO. En edición, arrastra los iconos para ordenarlos y usa la rueda para cambiar de página. Para devolver un acceso al escritorio, arrástralo fuera del grupo; Esc cancela.

Por defecto se copian los accesos. En configuración puedes activar el traslado desde el escritorio personal: el original solo se elimina tras guardar el grupo y verificar la copia. Los accesos del escritorio público permanecen. Grupos, posiciones y copias están en `%LOCALAPPDATA%\Orbit`; respalda toda la carpeta. Se conservan argumentos y directorios de trabajo. Si hay nombres duplicados se añade un número; la organización automática de Windows puede cambiar la posición. Al desinstalar se elimina la integración con el Explorador, pero se conservan los grupos.

Activa **Ajustar el centro de los grupos a la cuadrícula de iconos del escritorio** en los ajustes. Al crear un grupo o soltarlo después de arrastrarlo con Ctrl, su centro se ajusta a la celda libre más cercana del monitor de destino. Esta opción está desactivada de forma predeterminada.

Los grupos cerrados quedan detrás de las ventanas de las aplicaciones. Mantén pulsado el centro o elige **Editar** para mostrar todo el grupo por encima de las ventanas. RingPocket guarda el monitor y la posición de cada grupo para poder restaurarlos aunque Windows cambie la numeración de las pantallas.

## Actualizar RingPocket

Descarga el **instalador EXE** de la [última versión](https://github.com/MaximusStalsky/RingPocket/releases/latest) y ejecútalo desde la misma cuenta de Windows para actualizar la instalación existente. Los grupos conservarán su posición en cada monitor y los accesos directos de cada grupo seguirán en el orden que elegiste.

## Compilación y proyecto

Ejecuta `./build.ps1` en Windows PowerShell. Consulta la [guía de compilación](https://github.com/MaximusStalsky/RingPocket/blob/main/docs/BUILD.md), las pruebas y el [historial](https://github.com/MaximusStalsky/RingPocket/blob/main/CHANGELOG.md). Las sumas SHA-256 acompañan a cada versión. Concepto y mantenimiento: [MaximusStalsky](https://github.com/MaximusStalsky). Se aceptan issues y pull requests. Licencia [GPL-3.0-only](../LICENSE), © 2026 MaximusStalsky.
