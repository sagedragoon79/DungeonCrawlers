using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // How many more enemies the party's loot draws, beside its gold.
    public sealed partial class Hud
    {
        private static readonly Color CrowdRed = new Color(1f, 0.5f, 0.4f);

        private GameObject _crowdPlate;
        private Text _crowd;

        private void BuildCrowd()
        {
            Image plate = _kit.Frame(_fight.transform, "Crowd", _kit.Ui.Plate, PlateBack);
            // Right beside the clock, the kills and the gold.
            UiKit.Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(292f, -20f), new Vector2(144f, 44f));
            _covers.Add(plate);
            _crowd = AddNumber(plate.transform, "Crowd", 10f);
            _crowd.color = CrowdRed;
            _crowdPlate = plate.gameObject;
            _crowdPlate.SetActive(false);
        }

        private void DrawCrowd(CombatSim sim)
        {
            _crowdPlate.SetActive(sim.HaulLevel > 0);
            if (sim.HaulLevel > 0) _crowd.text = CrowdText(sim);
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadHaulEvent(CombatSim sim, in SimEvent simEvent)
        {
            if (simEvent.Type != SimEventType.CrowdGrew) return false;
            string more = CrowdText(sim).TrimStart('+');
            ShowBanner(_kit.Ui.Icon("Crowd"), CrowdRed, simEvent.Subject == 1 ? $"Monsters smell your loot! {more} more of them come."
                : sim.IsEscaping ? $"Your loot draws {more} more monsters. Boogie!" : $"Your loot draws {more} more monsters!");
            return true;
        }

        private static string CrowdText(CombatSim sim) => $"+{Mathf.RoundToInt(sim.Crowd * 100f)}%";
    }
}
