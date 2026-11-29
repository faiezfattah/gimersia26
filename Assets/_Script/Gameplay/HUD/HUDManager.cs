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
using Cysharp.Threading.Tasks;

namespace Gimersia.Gameplay
{
    [AlchemySerialize]
    public partial class HUDManager : MonoBehaviour
    {
        [Inject] LevelSystem _levelSystem;
        public CanvasGroup CanvasGroup;
        public float FadeDuration = 0.5f;
        [Title("Info Card")]
        public float AnimationRange = 110f;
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
        IDisposable[] _bag;
        MotionHandle _cardMotionHandle;
        [AlchemySerializeField, NonSerialized] public Dictionary<EntityTraitFlags, Sprite> TraitIcons = new ();

        List<RuleItem> _ruleTexts = new ();
        List<Rule> _currentRules = new();
        List<Image> _traitIcons = new();
        void Start()
        {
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
        public async UniTaskVoid Show()
        {
            await LMotion
                .Create(0, 1f, FadeDuration)
                .BindToAlpha(CanvasGroup);

            CanvasGroup.interactable = true;
            CanvasGroup.blocksRaycasts = true;
        }
        public async UniTaskVoid Hide()
        {
            CanvasGroup.interactable = false;
            CanvasGroup.blocksRaycasts = false;

            await LMotion
                .Create(1f, 0, FadeDuration)
                .BindToAlpha(CanvasGroup);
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
                .Create(CardRect.anchoredPosition.y, AnimationRange, 0.3f)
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
                .Create(CardRect.anchoredPosition.y, -AnimationRange, 0.3f)
                .WithEase(Ease.OutCubic)
                .BindToAnchoredPosition3DY(CardRect)
                .AddTo(this);

            ProfileIcon.sprite = null;
            ProfileIcon.color = new Color(1, 1, 1, 0);

            foreach (var text in _ruleTexts) Destroy(text.gameObject);

            foreach (var icon in _traitIcons) Destroy(icon.gameObject);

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
