Night Light Control 0.5.1 corrige el fallo 0xe0434352 observado al cerrar la aplicación o su auxiliar durante el apagado de Windows.

El programa y el instalador preparan una copia verificada de la biblioteca de WPF en los datos locales de la aplicación. La cargan antes de usar WPF y la mantienen disponible hasta que el proceso termina, aunque la carpeta temporal del ejecutable quede incompleta.

La prueba de regresión retira esa biblioteca de una carpeta temporal aislada mientras se ejecuta el programa y comprueba que WPF puede medir texto y salir correctamente.

Puedes actualizar desde **Actualizaciones** o descargar **NightLightControl-0.5.1-Setup.exe**. La distribución ZIP sigue disponible para uso portable.
