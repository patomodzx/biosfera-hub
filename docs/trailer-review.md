# Revisión del trailer HTML recibido

El archivo enviado por PatoModzX es una página HTML autónoma con un `canvas` 1920 × 1080. No contiene un MP4 ni una pista de audio pregrabada. El código dibuja la escena con Canvas 2D y genera sonido al iniciar mediante Web Audio; la duración programada es de once segundos y el visitante debe tocar la pantalla para empezar.

La idea valiosa es una esfera punteada, órbitas y pequeños iconos que llevan a la marca. Para el launcher, se adaptó ese concepto a una secuencia vectorial nativa: tres esferas con rebote se apilan, se unen en la biosfera, aparecen los accesos visuales de CPU, navegador e inicio, y finalmente el nombre. No se copió la lámpara ni la identidad de Pixar; el movimiento y los elementos son propios de Biosfera Hub.

Se conserva la decisión de no reproducir automáticamente el audio sintetizado del HTML. La intro nativa dura aproximadamente 4,4 segundos, no necesita WebView ni recursos externos y tiene un botón para omitirla. El HTML no se integra directamente como splash porque requeriría incorporar un motor de navegador o una película más larga dentro de una aplicación nativa. Si después se exporta un MP4, primero se deberá revisar el audio, la duración, el peso y la reproducción en equipos de destino.
