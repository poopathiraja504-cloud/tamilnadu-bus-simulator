using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Domain;
using TamilNaduBusSimulator.Vehicle;
using TamilNaduBusSimulator.World;
using UnityEngine;

namespace TamilNaduBusSimulator.UI
{
    public sealed class SessionHud : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private BusVehicleController bus;
        [SerializeField] private WorldConditionsController world;

        private Vector2 routeScroll;

        private void OnGUI()
        {
            if (session == null)
                session = GameSession.Instance;
            if (session == null || session.SaveData == null)
                return;

            float scale = Mathf.Clamp(Screen.width / 900f, 0.75f, 1.25f);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            GUILayout.BeginArea(new Rect(18f, 18f, 440f, Screen.height / scale - 36f), GUI.skin.box);
            GUILayout.Label("TAMIL NADU BUS SIMULATOR", GUI.skin.GetStyle("boldLabel"));
            GUILayout.Label("Balance: Rs " + session.SaveData.MoneyRupees +
                            "    Rank XP: " + session.SaveData.ExperiencePoints);
            if (bus != null)
                GUILayout.Label("Speed: " + bus.SpeedKph.ToString("0") + " km/h");
            if (world != null)
                GUILayout.Label(world.TimePeriod + "  |  " + world.Weather);

            GUILayout.Space(8f);
            GUILayout.Label(session.LastMessage, GUI.skin.GetStyle("wordWrappedLabel"));
            GUILayout.Space(8f);

            if (session.HasActiveRoute)
            {
                GUILayout.Label("Active route: " + session.ActiveRoute.Origin + " -> " +
                                session.ActiveRoute.Destination + " (" + session.ActiveRoute.DistanceKm + " km)");
                if (GUILayout.Button("Complete demo route"))
                    session.CompleteActiveRoute();
                if (GUILayout.Button("Pay Rs 120 toll"))
                    session.PayToll(120);
            }
            else
            {
                GUILayout.Label("Available Tamil Nadu routes");
                routeScroll = GUILayout.BeginScrollView(routeScroll, GUILayout.Height(200f));
                foreach (BusRoute route in TamilNaduRouteCatalog.All)
                {
                    if (!session.SaveData.UnlockedRouteIds.Contains(route.Id))
                        continue;

                    string label = route.Origin + " -> " + route.Destination + "  |  " +
                                   route.DistanceKm.ToString("0") + " km";
                    if (GUILayout.Button(label))
                        session.StartRoute(route.Id);
                }
                GUILayout.EndScrollView();
            }

            GUILayout.Space(8f);
            GUILayout.Label("Weather");
            GUILayout.BeginHorizontal();
            foreach (TamilNaduWeather weather in System.Enum.GetValues(typeof(TamilNaduWeather)))
            {
                if (GUILayout.Button(weather.ToString()))
                    world.SetWeather(weather);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (bus != null)
            {
                float steering = 0f;
                float throttle = 0f;
                float brake = 0f;
                GUILayout.BeginArea(new Rect(Screen.width / scale - 320f, Screen.height / scale - 130f, 300f, 110f));
                GUILayout.BeginHorizontal();
                if (GUILayout.RepeatButton("LEFT", GUILayout.Width(90f), GUILayout.Height(48f)))
                    steering = -1f;
                if (GUILayout.RepeatButton("RIGHT", GUILayout.Width(90f), GUILayout.Height(48f)))
                    steering = 1f;
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.RepeatButton("ACCELERATE", GUILayout.Width(145f), GUILayout.Height(48f)))
                    throttle = 1f;
                if (GUILayout.RepeatButton("BRAKE", GUILayout.Width(100f), GUILayout.Height(48f)))
                    brake = 1f;
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                bus.SetControls(steering, throttle, brake);
            }

            GUI.matrix = oldMatrix;
        }
    }
}
