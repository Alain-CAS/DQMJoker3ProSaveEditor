# DQMJoker3ProSaveEditor
A bilingual English and Spanish save editor for Dragon Quest Monsters: Joker 3 Professional (Nintendo 3DS), featuring monster creation, synthesis tools, stat validation, inventory management, equipment editing and save recovery.
Derived from the work made in: https://github.com/turtle-insect/DQMJoker3Pro

USAGE
Edit an exported `SaveData` file from Dragon Quest Monsters: Joker 3 Professional on your PC. This unofficial desktop editor lets you build a monster, compare two possible parents, organize your bag and check a save before restoring it to the game.
GET STARTED
Download the newest release from the repository’s Releases section. Extract the ZIP and run `DQMJoker3Pro.exe`. The Windows build includes the .NET runtime.
Keep an untouched backup of your exported save. Copy `SaveData` to a separate working folder.
For English, choose Idioma → English. Open the working file with File → Open save….
Make a small change. Check Monster review and Accessories → Check accessories and seals….
Choose File → Save a copy… and write to a different folder. Restore that copy using your usual save manager, keeping the expected filename, normally `SaveData`. Test it in the game before continuing.
> [!IMPORTANT]
> **Save a copy… leaves the original file open.** A later **Save** overwrites the active file. Open the new copy explicitly to keep editing it. Local checks cannot guarantee acceptance by the game or eligibility for online play.
What can I do?
Where to start
Change the player name, gold or bank balance
Edit stats, size, traits, skill trees, synthesis and ★★	
Create, clone or transfer a monster and plan a synthesis
Check equipment codes and edit seals	
Look up a species, track collection entries or change item quantities. Encyclopedia, bag and guide
Investigate warnings, compare saves or restore a monster in Monster review

Build from source

On Windows, install the .NET 10 SDK and run `Compilar.cmd` from the folder containing `DQMJoker3Pro.csproj`. The script publishes a self-contained executable to `Publicado\DQMJoker3Pro.exe`. The source archive is for developers. Players can use the Win64 ZIP.
Report a problem

Include the editor version, game edition, interface language, steps to reproduce, expected result and actual result. For a monster, add its species, size, synthesis stage, traits and relevant stat values. Remove personal details from screenshots and keep save files private.

---
**Castellano**

Edita en tu PC una partida exportada de Dragon Quest Monsters: Joker 3 Professional para Nintendo 3DS. Este editor no oficial te permite preparar un monstruo, comparar posibles progenitores, organizar la bolsa y revisar el archivo antes de volver a cargarlo en el juego.
Primeros pasos
Descarga la versión más actual desde Releases en este repositorio. Descomprime el ZIP y abre `DQMJoker3Pro.exe`. El ejecutable de Windows incluye el entorno de ejecución de .NET.
Conserva una copia intacta de tu partida exportada. Copia `SaveData` a una carpeta de trabajo.
Si la interfaz está en inglés, elige Language → Español. Abre el archivo de trabajo con Archivo → Abrir partida….
Haz un cambio pequeño. Comprueba Revisión de monstruos y Accesorios → Comprobar accesorios y sellos….
Elige Archivo → Guardar una copia… y usa una carpeta distinta. Restaura la copia con tu gestor de partidas habitual y conserva el nombre que espera el juego, normalmente `SaveData`. Pruébala en el juego antes de seguir avanzando.
> [!IMPORTANT]
> **Guardar una copia… deja abierto el archivo original.** Si después pulsas **Guardar**, sobrescribirás el archivo activo. Abre expresamente la copia si quieres seguir editándola. La revisión local no garantiza que el juego acepte los cambios ni que el monstruo sea apto para el modo online.
¿Qué puedo hacer?
Por dónde empezar
Cambiar el nombre del jugador, el oro o el saldo del banco
Editar atributos, tamaño, rasgos, habilidades, síntesis y ★★
Crear, clonar o transferir un monstruo y planificar una síntesis
Comprobar los códigos del equipo y editar sellos
Consultar especies, gestionar la colección o cambiar cantidades en enciclopedia, bolsa y manual
Investigar avisos, comparar partidas o recuperar un monstruo en Revisión de monstruos

Compilar desde el código fuente

En Windows, instala el SDK de .NET 10 y ejecuta `Compilar.cmd` en la carpeta que contiene `DQMJoker3Pro.csproj`. El script genera el ejecutable autónomo `Publicado\DQMJoker3Pro.exe`. Para jugar basta con el ZIP de Win64.
Comunicar un problema

Incluye la versión del editor, la edición del juego, el idioma de la interfaz, los pasos para reproducir el fallo, el resultado esperado y el observado. Si afecta a un monstruo, añade la especie, el tamaño, la síntesis, los rasgos y los atributos relevantes. Oculta los datos personales de las capturas y evita publicar tu partida.

---
References · Referencias

Guía de Oscar Brock · English and Spanish name reference / Nombres en castellano e inglés.

DQMJ3P 攻略GOGO · Dragon Quest 攻略の虎 · DQMJ3P 極限攻略

`Guia.txt` and `Readme.txt` in the release ZIP · Historial y notas incluidos en la descarga.

Unofficial community project. No game or save files are included in this documentation.  

Proyecto no oficial de la comunidad. Esta documentación no incluye el juego ni partidas.
