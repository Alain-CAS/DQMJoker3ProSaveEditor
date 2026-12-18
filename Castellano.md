# Guía de botones

## Archivo y datos generales

En los cuadros de selección, escribe para filtrar. Pulsa Aceptar o haz doble clic en una fila. Aplicar confirma el cambio en memoria. Cancelar descarta la propuesta de esa ventana y Cerrar sale de una consulta. Los campos editables de la ventana principal actualizan la sesión directamente.

* Abrir partida… — Selecciona el archivo exportado SaveData. Si falla la lectura, comprueba la edición del juego y que hayas extraído el archivo del ZIP.
* Guardar una copia… — Escribe la partida editada en otra ruta. También está en Datos generales. El original sigue activo.
* Guardar — Sobrescribe la partida activa. El editor guarda copias en la carpeta backup. Conserva además un original independiente.
* Exportar datos descifrados… — Guarda los datos internos sin cifrar para análisis avanzado. Usa una ruta distinta de tu partida.
* Importar datos descifrados… — Sustituye los datos de la sesión por un volcado compatible. Guarda antes cualquier edición pendiente. Para abrir una partida normal usa Abrir partida….
* Salir — Cierra la aplicación. Guarda antes los cambios que quieras conservar.
* Consultar objetos… — Consulta nombres e identificadores. Para añadir un objeto utiliza Bolsa.
* Idioma → Español / English — Cambia la interfaz sin cerrar la partida ni traducir apodos. La preferencia se guarda en %LOCALAPPDATA%\\DQMJoker3Pro\\language.txt. Algunas descripciones y notas pueden seguir en castellano.
* Datos generales — Edita el nombre del jugador, el oro que lleva encima y el saldo del banco. La versión es de solo lectura.

## Monstruos

Elige un ejemplar de Titular, Suplente o Reserva. Si dos tienen el mismo apodo, comprueba el número de serie. Puedes editar apodo, nivel, experiencia, PV y PM actuales y máximos, ataque, defensa, agilidad, sabiduría y puntos libres. Revisa la relación entre nivel y experiencia después de cambiarlos.

* 
* Añadir monstruo — Abre el creador y la transferencia desde otra partida.
* … junto a la especie — Abre el selector de especie. Vuelve a revisar tamaño, rasgo fijo y límites después del cambio.
* Ver ficha — Abre la entrada de la especie en la enciclopedia.
* Genealogía… — Edita las dos ramas familiares, los apodos de los progenitores y las especies de los cuatro abuelos. Cambiar una especie no actualiza su apodo.
* Árbol familiar… — Muestra el ejemplar y dos generaciones de antepasados sin modificar la ficha.
* Comparar y simular… — Elige dos ejemplares para comparar sus atributos y estimar una cría de nivel 1. No se crea una cría ni se consumen progenitores.
* Buscar síntesis… — Busca la especie objetivo por nombre, familia o ID. Examina rutas y ejemplares disponibles en el equipo y la reserva. Dos rutas alternativas pueden depender del mismo monstruo.
* Límites y síntesis… — Compara los seis valores guardados con la referencia de especie y las estimaciones actual, +100 y ★★. Consulta también los umbrales de EXP. Cómo leer los límites.
* Síntesis — Modifica el contador de +0 a +100. El editor llama X a +100. No genera antepasados ni reproduce una síntesis completa.
* Síntesis ★★… — Con +100, activa la doble estrella individual. Permite nivel 120, otro árbol y un 20 % más de presupuesto de rasgos. Para retirarla, resuelve los avisos y confirma. No desbloquea la historia ni ajusta automáticamente EXP y atributos.
* Comprobar código… — Examina el código interno y el umbral de EXP de nivel 120. Revisa la propuesta antes de pulsar Aplicar. Consulta Revisión para los cambios por lotes.
* Simientes… — Simula una supersimiente y muestra las posibles pérdidas en otros atributos. No consume objetos. El presupuesto es de 600 puntos. Cada PV o punto de ataque cuesta 2 y los demás cuestan 1. El subtotal excluye equipo y habilidades.
* Clonar en reserva — Copia el ejemplar en la primera plaza vacía con una serie nueva. Puede heredar errores del original. Comprueba también si comparte accesorio.
* Exportar monstruo… — Guarda un ejemplar con su serie en un archivo .j3mon del editor. No exporta el inventario de accesorios ni la partida completa.
* Importar monstruo… — Lee un .j3mon, comprueba el formato y añade el ejemplar a la reserva tras confirmar. Una serie ocupada bloquea la operación. Los archivos antiguos sin serie requieren especial cuidado.
* Historial… — Consulta los cambios registrados durante la sesión. Las entradas anteriores conservan el idioma en que se crearon.
* Exportar historial en TXT — Escribe el registro en un archivo de texto. Revisa los nombres y demás datos personales antes de compartirlo.

## Tamaño, rasgos y habilidades

Verde indica un valor dentro del máximo estimado, rojo indica que lo supera y gris que falta una estimación fiable o un dato. Pasa el ratón sobre el indicador. Los máximos de crecimiento excluyen las bonificaciones externas y pueden diferir de las estadísticas que ves en combate.

* Botón de tamaño — Pulsa el tamaño bajo Síntesis o los puntos de la primera fila de Rasgos. Compara los atributos antes de aplicar. El editor conserva su proporción respecto al máximo si dispone de estimaciones para ambos tamaños. En caso contrario conserva los valores.
* Sustituir los rasgos personalizados por los naturales del nuevo tamaño — Marca esta casilla para cargar los rasgos de referencia disponibles. Desmárcala para mantener los personalizados. Los árboles y sus puntos se conservan. Revisa los huecos sobrantes.
* Rasgos → … — La primera fila se reserva al tamaño. Las demás permiten elegir rasgos que no sean de tamaño. Comprueba el rasgo fijo, el número de huecos y el coste total.
* Restaurar rasgos naturales… — Previsualiza los rasgos de referencia de esa especie para el tamaño y etapa actuales. Al aplicar se sustituyen los personalizados.
* Habilidades → … — Elige un árbol y ajusta sus puntos. Revisa los puntos libres y evita árboles repetidos o fuera de las ranuras disponibles.

Cada grupo admite cuatro espacios. Cuerpo pequeño y normal usan uno, Megacuerpo dos, Gigacuerpo tres y Supergigacuerpo cuatro. Si el grupo se pasa, reorganízalo en el juego. El editor no mueve compañeros automáticamente.

7.5.2. En tamaño normal ★★, con ambos reflejos permanentes y sin acciones múltiples, se han observado 181 PV base para Limo rey platino con Metal duro y 289 PV base para Itaburu con Metal ultraduro. Estos valores se aplican solo a esas configuraciones.

## Creación y transferencias

En Monstruos → + Añadir monstruo, busca una especie y selecciónala antes de personalizarla. Elegir otra vuelve a cargar sus valores iniciales. Revisa apodo, tamaño, árbol inicial y genealogía en la vista previa.

* Rellenar — Vuelve a completar las dos ramas con la receta seleccionada. La opción manual sin genealogía vacía los campos. Úsalo antes de editar antepasados a mano.
* Sugerir abuelos — Busca una receta de dos progenitores para completar la rama seleccionada, si existe.
* Crear con ★★ y +100 (experimental, sin desbloquear la historia) — Prepara el nuevo ejemplar en la etapa avanzada. El progreso de la historia se mantiene.
* Crear experimental — Confirma el borrador y añade el ejemplar de nivel 1 a la reserva. Sus atributos iniciales son aproximaciones. Prueba la copia en el juego antes de usarlo en una síntesis.
* Transferir desde otra partida con la serie original… — Abre otro SaveData como origen. La lista muestra candidatos con una serie única y libre en el destino. Si hay una colisión, el ejemplar puede no aparecer.
* Añadir a la reserva — Confirma la transferencia del ejemplar elegido con su serie original. El inventario de accesorios de la otra partida permanece allí. Comprueba los vínculos del ejemplar importado.

Si el botón de creación está desactivado, lee el mensaje de la vista previa. Comprueba el apodo, el árbol inicial y que cada pareja de antepasados esté completa o vacía.

## Accesorios y sellos

Selecciona una pieza por su número de serie. Varias pueden tener el mismo nombre. Revisa quién la lleva antes de aplicar cambios a un accesorio compartido.

* Editar accesorio… — Cambia el tipo de una pieza existente y asigna sellos a sus ranuras abiertas. Conserva su serie y número de ranuras. Al aplicar se actualizan los códigos, los vínculos y las copias equipadas con esa serie.
* Cambiar sello libre… — Selecciona un sello sin asignar y su nueva bonificación. Mantiene la serie y recalcula el código. Para liberar uno, vacía su ranura en el accesorio y aplica primero.
* Comprobar accesorios y sellos… — Abre un informe de solo lectura con errores, avisos, accesorios, sellos y copias equipadas. Puedes copiar el texto. Consultarlo no cambia la partida.
* Aplicar en el informe — Solo aparece si se reconoce el fallo de códigos de la versión 7.5. Recalcula esos códigos sin alterar atributos ni reasignar sellos. Comprueba el informe de nuevo y guarda una copia.

Errores incluye códigos incorrectos, identificadores duplicados y problemas de ranuras o vínculos. Avisos señala, entre otros casos, piezas compartidas o diferencias entre una copia equipada y su registro en la bolsa. Antes de cambiar una pieza compartida, revisa todos sus portadores.

## Enciclopedia, bolsa y manual

En Enciclopedia, busca por nombre, familia, rasgo, árbol, combinación o ID y filtra por estado de registro. Selecciona una fila para leer la ficha. Usa Ctrl o Mayús para seleccionar varias.

* Registrar selección — Marca las especies elegidas en la colección sin añadir ejemplares a la reserva.
* Desmarcar selección — Retira la marca de colección. Las especies que todavía tienes están protegidas.
* Editar encuentros… — Marca o desmarca el indicador de encuentro. Es experimental. En algunos enemigos de historia la marca podría indicar una victoria. Prueba en una copia.
* Manual — Filtra por grupo y busca nombres, elementos o efectos. Para localizar qué árboles enseñan una técnica, elige Árboles de habilidades y escribe su nombre. Consulta los puntos necesarios en el resultado.

Ejemplo de edición individual. En Bolsa → Todos, desmarca Solo en bolsa, busca el objeto, selecciona su fila, escribe la cantidad y pulsa Aplicar o Intro. Una cantidad de cero lo retira.

* Todos — Permite filtrar y editar objetos individualmente. Los lotes se habilitan en Consumibles, Libros de habilidades, Materiales y Clave.
* Solo en bolsa — Muestra únicamente objetos con cantidad positiva.
* Solo cambios — Muestra las cantidades distintas de las que había al abrir la partida.
* Aplicar — Asigna la cantidad a la fila seleccionada si es editable y respeta su máximo. Los accesorios y sellos tienen su propia pestaña.
* Restaurar cantidad inicial — Recupera la cantidad de esa fila al abrir la partida.
* Añadir 1 a todos — Suma una unidad a cada objeto editable de la categoría, hasta su límite. Incluye los que estaban a cero.
* Poner todos en 99 — Fija cada cantidad en 99 o en el máximo individual si es menor. Puede reducir cantidades superiores a 99.
* Poner todos en 900 — Fija cada cantidad en 900 o en el máximo individual si es menor.
* Deshacer último lote — Revierte el último lote de esa categoría durante la sesión. Conserva las cantidades que después hayas cambiado a otro valor.

Los lotes afectan a toda la categoría, incluidas las filas ocultas por filtros. Modificar objetos Clave puede bloquear la historia. Conserva una partida anterior.

## Revisión de monstruos

Haz doble clic en una fila para ir al monstruo. Si el registro es compatible y el código previo coincide, el editor recalcula el código interno al modificar los campos cubiertos. Una ficha puede tener un código correcto y superar un límite del juego.

* Solo pendientes de reconstrucción — Filtra los registros con código pendiente o incidencias de EXP que detecta la reconstrucción.
* Solo ★★ — Filtra los monstruos con la marca de doble estrella.
* Nv. 120 con EXP pendiente — Localiza casos de nivel 120 con una posible incoherencia de experiencia o umbral.
* Comparar con copia… — Elige un guardado anterior como referencia para detectar diferencias. No sustituye la partida activa.
* Volver a la apertura — Usa de nuevo como referencia el estado inicial de la sesión. No deshace los cambios.
* Recuperar de copia… — Busca el ejemplar seleccionado en una copia anterior de la misma partida. Comprueba la vista previa y aplica para recuperar su ficha.
* Diagnosticar y reparar… — Muestra los hallazgos de la ficha y, cuando procede, ofrece devolver puntos sobrantes o ensayar un valor de síntesis con rasgos naturales. Puede abrirse solo en modo consulta.
* Devolver puntos sobrantes — Si está disponible, recorta el exceso de los árboles y lo devuelve al mismo ejemplar. La operación se bloquea si los puntos libres superarían 999.
* Reconstruir selección… — Revisa la propuesta para el ejemplar seleccionado. Puede recalcular su código y ajustar la EXP mínima o el umbral de nivel 120. Revisa los avisos antes de aplicar.
* Reconstruir lista filtrada… — Prepara la reconstrucción de los candidatos de la lista visible. Comprueba el número de cambios y los casos omitidos. Aplica solo si el alcance es el esperado.

Si el juego rechaza un monstruo, compara con una copia anterior, revisa los límites de los seis atributos y comprueba el equipo. Si persiste el problema, recupera el registro anterior antes de usarlo como progenitor. Ninguna comprobación local certifica la validez online.

