using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using Gimersia.Feature.Occupancy;
using LitMotion;
using LitMotion.Extensions;
using Oneiric.Core.EventBus;
using Reflex.Attributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Alchemy.Serialization;

namespace Gimersia.Gameplay
{
    [AlchemySerialize]
    public partial class HUDManager : MonoBehaviour
    {
        [Inject] LevelSystem _levelSystem;
        [Inject] OccupancyManager _occupancy;
        public CanvasGroup CanvasGroup;
        [Title("Info Card")]
        public RectTransform CardRect;
        public Image ProfileIcon;
        public TextMeshProUGUI ProfileName;
        public RectTransform RulesContainer;
        public RuleItem RulesItemPrefab;
        public RectTransform TraitsContainer;
        public Image TraitIconPrefab;
        [Title("Others")]
        public SubmitButtonAnimation SubmitButton;
        public ProgressBar ProgressBar;
        LevelData _currentData;
        IDisposable[] _bag;
        MotionHandle _cardMotionHandle;
        [AlchemySerializeField, NonSerialized] public Dictionary<EntityTraitFlags, Sprite> TraitIcons = new ();

        List<RuleItem> _ruleTexts = new ();
        List<Rule> _currentRules = new();
        List<Image> _traitIcons = new();
        void Start()
        {
            _levelSystem.StartLevel();
            HideCard();
            SubmitButton.OnClick.AddListener(OnSubmit);

            _bag = new IDisposable[] {
                EventBus<OccupantMovedEvent>.Bind(evt =>
                {
                    bool wasStage = evt.OldGrid != null && evt.OldGrid.gridType == GridType.Stage;
                    bool isStage = evt.NewGrid != null && evt.NewGrid.gridType == GridType.Stage;

                    if (!wasStage && isStage) ProgressBar.AddLevel();
                    else if (wasStage && !isStage) ProgressBar.RemoveLevel();
                })
            };
        }
        public void Show()
        {
            CanvasGroup.alpha = 1;
            CanvasGroup.interactable = true;
            CanvasGroup.blocksRaycasts = true;
        }
        public void Hide()
        {
            CanvasGroup.alpha = 0;
            CanvasGroup.interactable = false;
            CanvasGroup.blocksRaycasts = false;
        }

        public void SetButtonAvailable()
        {
            SubmitButton.SetAvailable();
        }
        public void SetButtonUnavailable() {
            SubmitButton.SetUnavailable();
        }

        void OnDestroy()
        {
            if (_cardMotionHandle.IsActive())
                _cardMotionHandle.Cancel();

            SubmitButton.OnClick.RemoveListener(OnSubmit);
            foreach (var item in _bag) item?.Dispose();
        }
        void OnSubmit()
        {
            _levelSystem.Submit();
        }

        public void UpdateCard(Entity entity)
        {
            foreach (var text in _ruleTexts)
            {
                Destroy(text.gameObject);
            }
            _ruleTexts.Clear();
            _currentRules.Clear();

            ProfileIcon.sprite = entity.Icon;
            ProfileIcon.color = new Color(1, 1, 1, 1);
            // TraitsContainer.text = string.Join("\n", entity.occupant.Traits.ToString().Split(','));
            ProfileName.text = entity.name;

            foreach (var rule in entity.occupant.Rules)
            {
                var text = Instantiate(RulesItemPrefab, RulesContainer);
                _ruleTexts.Add(text);
                _currentRules.Add(rule);
                text.SetText(rule.WantText);
                text.SetNormal();
            }

            foreach (var trait in TraitIcons)
            {
                if (!entity.occupant.Traits.HasFlag(trait.Key))
                    continue;
                    
                var icon = Instantiate(TraitIconPrefab, TraitsContainer.transform);
                icon.sprite = trait.Value;
                _traitIcons.Add(icon);
            }

            if (_cardMotionHandle.IsActive())
                _cardMotionHandle.Cancel();

            _cardMotionHandle = LMotion
                .Create(CardRect.anchoredPosition.y, 100f, 0.3f)
                .WithEase(Ease.OutBack)
                .BindToAnchoredPosition3DY(CardRect);
        }
        public void UpdateWants(List<Rule> rules)
        {
            if (rules == null)
            {
                foreach (var text in _ruleTexts)
                    text.SetNormal();
                return;
            }

            for (int i = 0; i < _ruleTexts.Count && i < _currentRules.Count; i++)
            {
                if (rules.Contains(_currentRules[i]))
                    _ruleTexts[i].SetNormal();
                else
                    _ruleTexts[i].SetCrossedOut();
            }
        }
        public void HideCard()
        {
            if (_cardMotionHandle.IsActive())
                _cardMotionHandle.Cancel();

            _cardMotionHandle = LMotion
                .Create(CardRect.anchoredPosition.y, -100f, 0.3f)
                .WithEase(Ease.OutCubic)
                .BindToAnchoredPosition3DY(CardRect);

            ProfileIcon.sprite = null;
            ProfileIcon.color = new Color(1, 1, 1, 0);
            // TraitsContainer.text = "";

            foreach (var text in _ruleTexts)
            {
                Destroy(text.gameObject);
            }

            foreach (var icon in _traitIcons)
            {
                Destroy(icon.gameObject);
            }

            _ruleTexts.Clear();
            _currentRules.Clear();
            _traitIcons.Clear();
        }
        public void UpdateLevel(LevelData data)
        {
            ProgressBar.SetTotalStep(data.TargetAnimalCount);
        }
    }
}
