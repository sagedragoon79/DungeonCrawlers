using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The tavern, where adventurers wait to be hired.
    public sealed partial class Menus
    {
        private const int OfferCards = 3;

        private readonly Card[] _offers = new Card[OfferCards];
        private readonly TraitNames[] _offerTraits = new TraitNames[OfferCards];
        private readonly Text[] _offerPrices = new Text[OfferCards];
        private GameObject _tavernScreen;
        private Text _tavernGold;
        private Text _tavernDetails;
        private Text _round;

        private void BuildTavernScreen()
        {
            _tavernScreen = Room("Tavern screen", "Tavern");
            _tavernGold = AddHeader(_tavernScreen);
            for (int i = 0; i < _offers.Length; i++)
            {
                int index = i;
                var size = new Vector2(350f, 400f);
                _offers[i] = AddCard(_tavernScreen.transform, 0f, size, 20, () => Hire(index));
                UiKit.Place((RectTransform)_offers[i].Button.transform, Top, new Vector2((i - 1) * 372f, -104f), size);
                WithTip(_offers[i].Button, () => index < _profile.Data.Offers.Count ? $"Hires {Profile.NameOf(_profile.Data.Offers[index])} for good. They wait at the dungeon gate." : "");
                _offerTraits[i] = AddTraitNames(_offers[i], size.x);
                _offerPrices[i] = _kit.Label(_offers[i].Button.transform, 28, TextAnchor.MiddleCenter);
                UiKit.Place(_offerPrices[i].rectTransform, Bottom, new Vector2(0f, 14f), new Vector2(320f, 40f));
            }

            _tavernDetails = _kit.Label(_tavernScreen.transform, 22, TextAnchor.MiddleCenter, true);
            _tavernDetails.color = UiKit.Muted;
            UiKit.Place(_tavernDetails.rectTransform, Bottom, new Vector2(0f, 128f), new Vector2(1100f, 64f));
            Button round = TextButton(_tavernScreen.transform, "", new Vector2(0f, 32f), 560f, () => Try(_profile.BuyNewOffers()));
            WithTip(round, "Three other heroes take the seats. Nobody is hired by that.");
            _round = round.GetComponentInChildren<Text>();
        }

        private void Hire(int index)
        {
            if (index < _profile.Data.Offers.Count) Try(_profile.Hire(_profile.Data.Offers[index]));
        }

        private void RefreshTavern()
        {
            _tavernGold.text = GoldText;
            for (int i = 0; i < _offers.Length; i++)
            {
                // An empty seat stays on screen, so a gamepad always has somewhere to go.
                bool isTaken = i < _profile.Data.Offers.Count;
                Card card = _offers[i];
                card.Portrait.enabled = _offerTraits[i].Class.enabled = _offerTraits[i].Race.enabled = isTaken;
                if (!isTaken)
                {
                    card.Title.text = "Empty seat";
                    card.Title.color = UiKit.Muted;
                    card.Subtitle.text = card.Body.text = _offerPrices[i].text = "";
                    continue;
                }

                HeroProgress offer = _profile.Data.Offers[i];
                HeroInfo info = HeroInfo.For(offer.Type);
                card.Portrait.sprite = PortraitOf(offer);
                DrawTraitNames(_offerTraits[i], offer);
                card.Title.text = Profile.NameOf(offer);
                card.Title.color = info.Color;
                card.Subtitle.text = $"{_profile.TitleOf(offer)}, level {offer.Level}";
                card.Body.text = $"{offer.People.Description}\n\n{info.Summary.Split('\n')[0]}";
                ShowGoldCost(_offerPrices[i], false, _profile.HirePrice);
            }

            _tavernDetails.text = _profile.HeroCount == Profile.HeroesInTheWorld
                ? "Every hero in the world is yours!"
                : $"You have {_profile.HeroCount} of {Profile.HeroesInTheWorld} heroes. New faces come after every run you finish.\n" +
                  "Heroes you free from cages in the dungeons join for nothing.";
            _round.text = $"Buy a round for new faces: {Profile.NewOffersPrice:N0} gold";
            _round.color = _profile.CanBuyNewOffers ? Color.white : UiKit.Muted;
        }

        private Sprite PortraitOf(HeroProgress hero) => _kit.Art.Hero(hero.Type, hero.People);
    }
}
