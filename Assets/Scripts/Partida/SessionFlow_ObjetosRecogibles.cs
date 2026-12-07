// Colocación, recogida y uso de la radio, la tiza y el cable durante la exploración.
// Archivo parcial de SessionFlow. Las tres interacciones comparten la regla de recogida.

using UnityEngine;
using static Backfranz.Playable.CampusWorld;

namespace Backfranz.Playable
{
    public sealed partial class SessionFlow
    {
        // Estos objetos se ven en ambas fases. La partida guarda si se recogieron y
        // esta clase conserva sus datos y sus dos representaciones durante la ejecución.
        sealed class Recogible
        {
            public readonly string Sala, Nombre, Sprite, Mensaje;
            public readonly Vector2Int Celda;
            public readonly float Tamano, Alcance;
            public readonly GameObject[] Vistas = new GameObject[2];

            public Recogible(string sala, Vector2Int celda, float tamano, float alcance,
                string nombre, string sprite, string mensaje)
            {
                Sala = sala;
                Celda = celda;
                Tamano = tamano;
                Alcance = alcance;
                Nombre = nombre;
                Sprite = sprite;
                Mensaje = mensaje;
            }
        }

        bool EnSalaDelObjeto(Recogible objeto) =>
            IsUpperInterior(Room) && UpperInteriorName(Room) == objeto.Sala;

        void MostrarRecogible(Recogible objeto, bool recogido)
        {
            if (recogido || !EnSalaDelObjeto(objeto)) return;

            int fase = IsDark(Room) ? 1 : 0;
            if (!objeto.Vistas[fase])
                objeto.Vistas[fase] = World.PlaceCollectible(Room, World.Cell(Room, objeto.Celda.x, objeto.Celda.y),
                    objeto.Tamano, objeto.Nombre, objeto.Sprite);
        }

        // El aviso se consulta desde una celda antes del objeto. Solo una pulsación
        // confirma la recogida, cambia el inventario y oculta el sprite en ambas fases.
        bool IntentarRecoger(Recogible objeto, ref bool recogido, bool interactuar, out string aviso)
        {
            aviso = "";
            if (recogido || !EnSalaDelObjeto(objeto) ||
                !Near(World.Cell(Room, objeto.Celda.x, objeto.Celda.y - 1), objeto.Alcance))
                return false;

            aviso = "Recoger · " + objeto.Nombre;
            if (!interactuar) return true;

            recogido = true;
            foreach (var vista in objeto.Vistas)
                if (vista) vista.SetActive(false);
            Sound.PickUp();
            Notify(objeto.Mensaje, 3);
            return true;
        }

        // Radio. La sala y el progreso determinan el mensaje que se escucha.
        const string RadioItemName="Radio de mano", RadioItemSprite="utileria-radio-mano";
        bool hasCampusRadio;
        readonly Recogible radioRecogible = new("Streaming", new Vector2Int(4, 10), .57f, .85f,
            RadioItemName, RadioItemSprite, "Recogiste la radio de mano.");

        void ShowCampusRadio() => MostrarRecogible(radioRecogible, hasCampusRadio);

        bool TryCampusRadio(bool interact, out string prompt) =>
            IntentarRecoger(radioRecogible, ref hasCampusRadio, interact, out prompt);

        string CampusRadioMessage()
        {
            if(!IsDark(Room))return "Lina · Prueba de sonido. Si me escuchas, la radio funciona.";
            if(finaleStage>0)return "Camila · El equipo está junto al portón. Sigue las marcas del piso hasta el giro.";
            if(Room==ForFloor(3,true)||IsDarkUpperInterior(Room)&&Floor(Room)==3)
            {
                if(!SignalsComplete)return "Voz entrecortada · Sonido está cerrado. La puerta necesita la red de señales.";
                if(!acousticsApproved)return "Lina · Busca las pistas de Streaming, Fotografía y Sala Mac antes de entrar en Sonido.";
                return "Lina · El canal acústico ya responde. Avísales a los demás.";
            }
            return "Canal de emergencia · "+EscapeObjective();
        }

        void ListenCampusRadio()
        {
            if(!hasCampusRadio||!BackpackOpen)return;
            Sound.RecordedVoice();
            backpackDescription.text=CampusRadioMessage();
        }

        // Tiza. Permite dejar una marca en el pasillo que se repite.
        const string ChalkName="Tiza blanca", ChalkSprite="utileria-tiza-blanca";
        bool hasClassroomChalk, classroomLoopSeen, classroomChalkMarked;
        bool classroomMarkVisible;
        readonly Recogible tizaRecogible = new("Aula 4A", new Vector2Int(3, 10), .58f, .88f,
            ChalkName, ChalkSprite, "Recogiste la tiza blanca.");
        bool InClassroomLoopHall=>Room==ForFloor(4,true);
        Vector2 ClassroomLocal(Vector2 point)=>point-World.Cell(Room,0,0);

        void EnterClassrooms()
        {
            if(InClassroomLoopHall)
            {
                if(classroomLoopSeen)World.ShowClassroomTurnoff(Room);
                if(classroomChalkMarked)ShowClassroomMark();
                return;
            }
            MostrarRecogible(tizaRecogible, hasClassroomChalk);
        }

        void ShowClassroomMark()
        {
            if(classroomMarkVisible)return;
            World.ShowClassroomChalkMark(Room);
            classroomMarkVisible=true;
        }

        bool TryClassroomChalk(bool interact,out string prompt)
        {
            if (IntentarRecoger(tizaRecogible, ref hasClassroomChalk, interact, out prompt)) return true;
            if(!InClassroomLoopHall)return false;
            var turnoff=World.ClassroomTurnoff(Room);
            if(classroomLoopSeen&&Near(turnoff,.83f))
            {
                prompt="Cruzar · Desvío hacia observación";
                if(interact)UseDoor(turnoff,Room,World.Cell(Room,22,8));
                return true;
            }
            if(!hasClassroomChalk||!Near(World.Cell(Room,11,4),.82f))return false;
            prompt=classroomChalkMarked?"Revisar marca · 4B":"Marcar con tiza · 4B";
            if(interact)
            {
                if(classroomChalkMarked)Notify("Mi marca sigue en el mismo sitio.",3);
                else
                {
                    classroomChalkMarked=true;
                    ShowClassroomMark();
                    Sound.Click();
                    Notify("Dejé una cruz bajo el 4B. Así sabré si vuelvo al mismo lugar.",4);
                }
            }
            return true;
        }

        internal bool ObserveClassroomLoop(Vector2 from,Vector2 to)
        {
            if(!InClassroomLoopHall||Horror!=HorrorState.Active)return false;
            var point=ClassroomLocal(to);
            if(point.x<22.45f||point.y<2.6f||point.y>5.4f||ClassroomLocal(from).x>=22.45f)return false;
            Player.transform.position=World.Cell(Room,11,4)+Vector2.right*.45f;
            if(!classroomLoopSeen)
            {
                classroomLoopSeen=true;
                World.ShowClassroomTurnoff(Room);
            }
            Sound.DistantKnock();
            Notify(classroomChalkMarked?"Volví a mi cruz bajo el 4B. Vi una luz verde antes de la segunda placa.":
                "Otra vez el 4B. La luz verde queda antes de la segunda placa.",4.5f);
            return true;
        }

        string ClassroomLoopThought()
        {
            if(!InClassroomLoopHall)return null;
            var point=ClassroomLocal(Player.Position);
            if(point.y>=5.6f||point.x<9||point.x>24)return null;
            if(classroomLoopSeen)return "El pasillo se repite. Puedo tomar el desvío junto a la luz verde antes del segundo 4B.";
            if(classroomChalkMarked)return "Dejé una cruz bajo el 4B. Si vuelvo a verla, sabré que el pasillo dio la vuelta.";
            return "El 4B aparece dos veces. Debería fijarme en las placas y en la luz verde.";
        }

        // Cable. Alimenta una lámpara para convertirla en refugio.
        const string WorkshopCableName="Cable de extensión", WorkshopCableSprite="utileria-bobina-cable";
        bool hasWorkshopCable;
        int workshopLamp;
        readonly Recogible cableRecogible = new("Taller", new Vector2Int(14, 10), .62f, .85f,
            WorkshopCableName, WorkshopCableSprite, "Recogiste el cable de extensión.");

        bool InDarkWorkshopHall=>Room==ForFloor(5,true);

        void EnterWorkshop()
        {
            if(InDarkWorkshopHall)World.SetWorkshopLight(workshopLamp-1);
            MostrarRecogible(cableRecogible, hasWorkshopCable);
        }

        bool TryWorkshopCable(bool interact,out string prompt)
        {
            if (IntentarRecoger(cableRecogible, ref hasWorkshopCable, interact, out prompt)) return true;
            if(!InDarkWorkshopHall)return false;
            for(int i=0;i<2;i++)
            {
                if(!Near(World.WorkshopSocket(Room,i),.88f))continue;
                int lamp=i+1;
                bool connected=workshopLamp==lamp;
                prompt=connected?"Desconectar · Recuperar cable":
                    !hasWorkshopCable||workshopLamp!=0?"Revisar · Lámpara de trabajo":"Conectar cable · Encender lámpara";
                if(!interact)return true;
                if(!hasWorkshopCable)Notify("Esta lámpara necesita el cable del Taller.",3);
                else if(workshopLamp!=0&&!connected)Notify("El cable sigue enchufado en "+WorkshopLampLocation()+".",3);
                else
                {
                    workshopLamp=connected?0:lamp;
                    World.SetWorkshopLight(workshopLamp-1);
                    Sound.ToggleSwitch();
                    Notify(connected?"Recuperé el cable. La lámpara se apagó.":
                        "La lámpara encendió. Podemos reunirnos bajo esta luz.",3.8f);
                }
                return true;
            }
            return false;
        }

        string WorkshopLampLocation()=>workshopLamp==1?"el banco junto a Aula de grupos":"la mesa de montaje del pasillo inferior";

        bool NearWorkshopRefuge()=>workshopLamp>0&&InDarkWorkshopHall&&Near(World.WorkshopRefuge(Room,workshopLamp-1),.94f);

        string WorkshopRescueThought()
        {
            if(escorting!=ElenaEscort+1||(!InDarkWorkshopHall&&!IsEscortSource(ElenaEscort,Room)))return null;
            return workshopLamp>0?"Puedo llevar a Elena a la luz de "+WorkshopLampLocation()+".":
                "Tengo que acompañar a Elena hasta la luz que sigue encendida en el extremo este.";
        }
    }
}
