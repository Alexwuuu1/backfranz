# Guía del código de Backfranz

Busca por tema en español. La [guía completa de estudio](Defensa/Backfranz-Guia-Completa-en-4-Partes.pdf) sigue los nombres actuales. Si estás usando la guía de una entrega anterior, usa la columna «Nombre anterior» para localizar el archivo.

| Parte | Tema de estudio |
|---|---|
| [1 · Alejandro](Defensa/Backfranz-Parte-1-Alejandro.pdf) | Inicio, controles e inducción |
| [2 · Alex Joel](Defensa/Backfranz-Parte-2-Alex-Joel.pdf) | Campaña de terror y escape |
| [3 · Cristopher](Defensa/Backfranz-Parte-3-Cristopher.pdf) | Campus y diseño de niveles |
| [4 · Galilea](Defensa/Backfranz-Parte-4-Galilea.pdf) | Presentación y verificación |

## Las cuatro carpetas del juego

```text
Assets/Scripts/
├── Partida/       Reglas, progreso y guardado
├── Mapa/          Pisos, salas, puertas y personajes
├── Jugador/       Controles, movimiento y animación de Yamil
└── Presentacion/  Menú, interfaz, gráficos y sonido
```

Las escenas se abren desde `Assets/Scenes`. Las pruebas y los exportadores están en `Assets/Editor`.

## Por dónde empezar

| Si necesitas explicar… | Abre este archivo | Busca |
|---|---|---|
| Cómo abre el menú la partida | [BackfranzUI.cs](../Assets/Scripts/Presentacion/BackfranzUI.cs) | `Play`, `Continue` |
| Cómo arranca y quién coordina el juego | [SessionFlow.cs](../Assets/Scripts/Partida/SessionFlow.cs) | `Start`, `Enter`, `Interact` |
| Cómo se mueve Yamil y por qué no atraviesa paredes | [ExplorerMotor.cs](../Assets/Scripts/Jugador/ExplorerMotor.cs) | `Move`, `TouchDirection` |
| Cómo se construye y activa un piso | [CampusWorld.cs](../Assets/Scripts/Mapa/CampusWorld.cs) | `Show`, `Build`, `CanStand` |
| Qué cambia al recibir la credencial | [SessionFlow_Dialogos.cs](../Assets/Scripts/Partida/SessionFlow_Dialogos.cs) | `TryTalk`, `RegisterAtReception` |
| Cómo se reutiliza una regla para tres objetos | [SessionFlow_ObjetosRecogibles.cs](../Assets/Scripts/Partida/SessionFlow_ObjetosRecogibles.cs) | `Recogible`, `IntentarRecoger` |
| Cuándo empieza el terror | [SessionFlow.cs](../Assets/Scripts/Partida/SessionFlow.cs) | `ChooseFloor`, `Travel` |
| Qué guarda el juego y cómo lo recupera | [SessionFlow_Guardado.cs](../Assets/Scripts/Partida/SessionFlow_Guardado.cs) | `SaveData`, `SaveGame`, `RestoreRequestedSave` |
| Dónde están los tres finales | [EscapeArchive.cs](../Assets/Scripts/Partida/EscapeArchive.cs) | `Title`, `Story`, `Unlock` |
| Cómo se automatiza una partida de prueba | [BackfranzPlayableSmoke.cs](../Assets/Editor/BackfranzPlayableSmoke.cs) | `Run`, `Check` |

Para seguir la credencial en vivo, empieza en `ExplorerMotor.Interact`, pasa por `SessionFlow.Interact` y continúa hacia `TryTalk`. La conversación de Recepción lleva `RegisterAtReception` como acción de cierre. Al terminar, la sesión registra los documentos y el objetivo de inducción indica el paso siguiente.

`partial` permite escribir una clase en varios archivos. Por eso `SessionFlow_Dialogos.cs` puede acceder al progreso de `SessionFlow_Guardado.cs`. Siguen siendo partes del mismo objeto de sesión.

## Cuatro ejemplos para leer el código

- **Ternario.** En `ExplorerMotor.Move`, la expresión `sprinting ? 4.5f : 3.2f` elige la velocidad según un valor booleano. El operador devuelve una de las dos velocidades.
- **Enumeración.** `SessionFlow.HorrorState` reúne las fases del terror con nombres. `ChooseFloor` pasa la sesión a `Pending` cuando Yamil baja desde la biblioteca con la inducción completa.
- **Guardado.** `SaveData` agrupa los datos del jugador y de la campaña. `SaveGame` los convierte en JSON, y `RestoreRequestedSave` usa ese estado para reconstruir la partida.
- **Clase reutilizable.** `Recogible` describe la sala, la celda, el alcance y la apariencia de un objeto. `IntentarRecoger` usa esos datos para aplicar la misma regla a la radio, la tiza y el cable. `ref` le permite actualizar la variable de inventario que le pasa cada objeto.

## Menú, arte y herramientas

| Tema | Archivos |
|---|---|
| Interfaz y animación | [BackfranzUI.cs](../Assets/Scripts/Presentacion/BackfranzUI.cs), [BackfranzTransition.cs](../Assets/Scripts/Presentacion/BackfranzTransition.cs), [UiPolish.cs](../Assets/Scripts/Presentacion/UiPolish.cs) |
| Aspecto, audio y galería | [CampusLook.cs](../Assets/Scripts/Presentacion/CampusLook.cs), [BackfranzAudio.cs](../Assets/Scripts/Presentacion/BackfranzAudio.cs), [EscapeExtras.cs](../Assets/Scripts/Presentacion/EscapeExtras.cs) |
| Importación de recursos | [BackfranzArtImport.cs](../Assets/Editor/BackfranzArtImport.cs), [BackfranzAudioImport.cs](../Assets/Editor/BackfranzAudioImport.cs) |
| Exportación y pruebas | [BackfranzExport.cs](../Assets/Editor/BackfranzExport.cs), [BackfranzMapAudit.cs](../Assets/Editor/BackfranzMapAudit.cs), [BackfranzSmoke.cs](../Assets/Editor/BackfranzSmoke.cs), [BackfranzPlayableSmoke.cs](../Assets/Editor/BackfranzPlayableSmoke.cs) |
| Código de los primeros hitos | [PlayerMovement2D.cs](../Assets/Scripts/Jugador/PlayerMovement2D.cs), [Hito2Setup.cs](../Assets/Editor/Hito2Setup.cs), [Hito3Setup.cs](../Assets/Editor/Hito3Setup.cs) |

## Reglas y progreso de la partida

Clase principal [SessionFlow.cs](../Assets/Scripts/Partida/SessionFlow.cs).

| Archivo actual | Nombre anterior |
|---|---|
| [SessionFlow_Acompanamiento.cs](../Assets/Scripts/Partida/SessionFlow_Acompanamiento.cs) | SessionFlow.Escort.cs |
| [SessionFlow_Acustica.cs](../Assets/Scripts/Partida/SessionFlow_Acustica.cs) | SessionFlow.Acoustics.cs |
| [SessionFlow_Apagon.cs](../Assets/Scripts/Partida/SessionFlow_Apagon.cs) | SessionFlow.Blackout.cs |
| [SessionFlow_Dialogos.cs](../Assets/Scripts/Partida/SessionFlow_Dialogos.cs) | SessionFlow.Dialogue.cs |
| [SessionFlow_Diario.cs](../Assets/Scripts/Partida/SessionFlow_Diario.cs) | SessionFlow.Journal.cs |
| [SessionFlow_Equipo.cs](../Assets/Scripts/Partida/SessionFlow_Equipo.cs) | SessionFlow.Team.cs |
| [SessionFlow_Escaleras.cs](../Assets/Scripts/Partida/SessionFlow_Escaleras.cs) | SessionFlow.Stairs.cs |
| [SessionFlow_Escape.cs](../Assets/Scripts/Partida/SessionFlow_Escape.cs) | SessionFlow.Escape.cs |
| [SessionFlow_Galeria.cs](../Assets/Scripts/Partida/SessionFlow_Galeria.cs) | SessionFlow.Gallery.cs |
| [SessionFlow_Guardado.cs](../Assets/Scripts/Partida/SessionFlow_Guardado.cs) | SessionFlow.Save.cs |
| [SessionFlow_Auditorio.cs](../Assets/Scripts/Partida/SessionFlow_Auditorio.cs) | SessionFlow.AuditoriumTools.cs, SessionFlow.AuditoriumRescue.cs |
| [SessionFlow_Induccion.cs](../Assets/Scripts/Partida/SessionFlow_Induccion.cs) | SessionFlow.Induction.cs |
| [SessionFlow_Investigacion.cs](../Assets/Scripts/Partida/SessionFlow_Investigacion.cs) | SessionFlow.Investigation.cs |
| [SessionFlow_Mantenimiento.cs](../Assets/Scripts/Partida/SessionFlow_Mantenimiento.cs) | SessionFlow.Maintenance.cs |
| [SessionFlow_Mochila.cs](../Assets/Scripts/Partida/SessionFlow_Mochila.cs) | SessionFlow.Backpack.cs |
| [SessionFlow_ObjetosRecogibles.cs](../Assets/Scripts/Partida/SessionFlow_ObjetosRecogibles.cs) | SessionFlow.Radio.cs, SessionFlow.Classrooms.cs, SessionFlow.Workshop.cs |
| [SessionFlow_Rescates.cs](../Assets/Scripts/Partida/SessionFlow_Rescates.cs) | SessionFlow.Rescues.cs |
| [SessionFlow_Senales.cs](../Assets/Scripts/Partida/SessionFlow_Senales.cs) | SessionFlow.Signals.cs |
| [SessionFlow_Servicios.cs](../Assets/Scripts/Partida/SessionFlow_Servicios.cs) | SessionFlow.Services.cs |
| [SessionFlow_TramoFinal.cs](../Assets/Scripts/Partida/SessionFlow_TramoFinal.cs) | SessionFlow.Finale.cs |
| [SessionFlow_Tutorial.cs](../Assets/Scripts/Partida/SessionFlow_Tutorial.cs) | SessionFlow.Tutorial.cs |

## Mapa, espacios y objetos

Clase principal [CampusWorld.cs](../Assets/Scripts/Mapa/CampusWorld.cs).

| Archivo actual | Nombre anterior |
|---|---|
| [CampusWorld_Aulas.cs](../Assets/Scripts/Mapa/CampusWorld_Aulas.cs) | CampusWorld.Classrooms.cs |
| [CampusWorld_Biblioteca.cs](../Assets/Scripts/Mapa/CampusWorld_Biblioteca.cs) | CampusWorld.Library.cs |
| [CampusWorld_Calle.cs](../Assets/Scripts/Mapa/CampusWorld_Calle.cs) | CampusWorld.Street.cs |
| [CampusWorld_Computacion.cs](../Assets/Scripts/Mapa/CampusWorld_Computacion.cs) | CampusWorld.Computing.cs |
| [CampusWorld_Galeria.cs](../Assets/Scripts/Mapa/CampusWorld_Galeria.cs) | CampusWorld.Gallery.cs |
| [CampusWorld_Interiores.cs](../Assets/Scripts/Mapa/CampusWorld_Interiores.cs) | CampusWorld.Rooms.cs |
| [CampusWorld_Mantenimiento.cs](../Assets/Scripts/Mapa/CampusWorld_Mantenimiento.cs) | CampusWorld.Maintenance.cs |
| [CampusWorld_Paredes.cs](../Assets/Scripts/Mapa/CampusWorld_Paredes.cs) | CampusWorld.Walls.cs |
| [CampusWorld_PasillosNocturnos.cs](../Assets/Scripts/Mapa/CampusWorld_PasillosNocturnos.cs) | CampusWorld.DarkHalls.cs |
| [CampusWorld_Personajes.cs](../Assets/Scripts/Mapa/CampusWorld_Personajes.cs) | CampusWorld.People.cs |
| [CampusWorld_PlantaBaja.cs](../Assets/Scripts/Mapa/CampusWorld_PlantaBaja.cs) | CampusWorld.Ground.cs |
| [CampusWorld_Puertas.cs](../Assets/Scripts/Mapa/CampusWorld_Puertas.cs) | CampusWorld.Doors.cs |
| [CampusWorld_Salud.cs](../Assets/Scripts/Mapa/CampusWorld_Salud.cs) | CampusWorld.Health.cs |
| [CampusWorld_Servicios.cs](../Assets/Scripts/Mapa/CampusWorld_Servicios.cs) | CampusWorld.Services.cs |
| [CampusWorld_Taller.cs](../Assets/Scripts/Mapa/CampusWorld_Taller.cs) | CampusWorld.Workshop.cs |
