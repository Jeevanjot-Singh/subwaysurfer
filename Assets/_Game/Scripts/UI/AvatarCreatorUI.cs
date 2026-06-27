using System;
using Game.Avatar;
using Game.Core;
using Game.Data;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>
    /// Avatar-creator screen: category tabs (Face/Hair/Body/Outfit/Accessories) on the right, live
    /// 3D preview on the left (rendered by the scene, not here). Builds visual swatch cards from the
    /// catalog for the active tab and routes edits to <see cref="AvatarCreator"/>. Color wheels and
    /// dual-handle morph sliders are authored in UXML; this wires their callbacks.
    /// </summary>
    public sealed class AvatarCreatorUI : UIScreen
    {
        private AvatarCreator _creator;
        private VisualElement _optionGrid;
        private Button _faceTab, _hairTab, _bodyTab, _outfitTab, _accessoryTab;
        private Button _randomize, _save, _play, _back;

        public void Configure(AvatarCreator creator)
        {
            _creator = creator;
            ShowTab(CosmeticCategory.Hair);
        }

        protected override void OnBound()
        {
            _optionGrid = Q<VisualElement>("option-grid");
            _faceTab = Q<Button>("tab-face");
            _hairTab = Q<Button>("tab-hair");
            _bodyTab = Q<Button>("tab-body");
            _outfitTab = Q<Button>("tab-outfit");
            _accessoryTab = Q<Button>("tab-accessories");

            _randomize = Q<Button>("randomize-button");
            _save = Q<Button>("save-button");
            _play = Q<Button>("play-button");
            _back = Q<Button>("back-button");

            if (_faceTab != null) _faceTab.clicked += () => ShowTab(CosmeticCategory.FaceFeature);
            if (_hairTab != null) _hairTab.clicked += () => ShowTab(CosmeticCategory.Hair);
            if (_bodyTab != null) _bodyTab.clicked += ShowBody;
            if (_outfitTab != null) _outfitTab.clicked += () => ShowTab(CosmeticCategory.Outfit);
            if (_accessoryTab != null) _accessoryTab.clicked += () => ShowTab(CosmeticCategory.Accessory);

            if (_randomize != null) _randomize.clicked += () => _creator?.Randomize();
            if (_save != null) _save.clicked += () => _creator?.SavePreset(0);
            if (_play != null) _play.clicked += ExportAndPlay;
            if (_back != null) _back.clicked += () => GameManager.Instance.ReturnToMenu();
        }

        protected override bool ShouldShow(GameState state) => state == GameState.AvatarCreator;

        private void ExportAndPlay()
        {
            _creator?.Export();
            GameManager.Instance.ReturnToMenu(); // back to menu; player taps Play to run
        }

        // ---- Tab population --------------------------------------------------------------------

        private void ShowTab(CosmeticCategory category)
        {
            if (_optionGrid == null || _creator == null) return;
            _optionGrid.Clear();
            var cat = _creator.Catalog;

            switch (category)
            {
                case CosmeticCategory.Hair:
                    AddCard("None", () => _creator.SetHair(""));
                    foreach (var h in cat.Hair) AddItemCard(h, () => _creator.SetHair(h.Id));
                    break;

                case CosmeticCategory.Outfit:
                    foreach (var c in cat.Clothing)
                        AddItemCard(c, () => _creator.EquipClothing(c.ClothingSlot, c.Id,
                            UnityEngine.Color.white, UnityEngine.Color.gray, PatternType.Solid));
                    break;

                case CosmeticCategory.Accessory:
                    foreach (var a in cat.Accessories)
                        AddItemCard(a, () => _creator.EquipAccessory(a.AccessorySlot, a.Id, UnityEngine.Color.white));
                    break;

                case CosmeticCategory.FaceFeature:
                    for (int i = 0; i < 5; i++)
                    {
                        var shape = (FaceShape)i;
                        AddCard(shape.ToString(), () => _creator.SetFaceShape(shape, 0f));
                    }
                    break;
            }
        }

        private void ShowBody()
        {
            // Body uses sliders, not cards; the UXML body panel's sliders bind here.
            _optionGrid?.Clear();
            BindSlider("height-slider", v => { _creator.Current.Height = v; _creator.Refresh(); });
            BindSlider("build-slider", v => { _creator.Current.Build = v; _creator.Refresh(); });
            BindSlider("arm-slider", v => { _creator.Current.ArmLength = v; _creator.Refresh(); });
            BindSlider("leg-slider", v => { _creator.Current.LegLength = v; _creator.Refresh(); });
            BindSlider("torso-slider", v => { _creator.Current.TorsoLength = v; _creator.Refresh(); });
        }

        private void BindSlider(string name, Action<float> onChange)
        {
            var slider = Root.Q<Slider>(name);
            if (slider == null) return;
            slider.RegisterValueChangedCallback(evt => onChange(evt.newValue));
        }

        private void AddItemCard(CosmeticItemSO item, Action onClick)
        {
            if (item == null) return;
            var card = new Button { text = item.DisplayName };
            card.AddToClassList("swatch-card");
            card.AddToClassList($"rarity-{item.Rarity.ToString().ToLowerInvariant()}");
            if (item.Thumbnail != null)
                card.style.backgroundImage = new StyleBackground(item.Thumbnail);
            card.clicked += onClick;
            _optionGrid.Add(card);
        }

        private void AddCard(string label, Action onClick)
        {
            var card = new Button { text = label };
            card.AddToClassList("swatch-card");
            card.clicked += onClick;
            _optionGrid.Add(card);
        }
    }
}
