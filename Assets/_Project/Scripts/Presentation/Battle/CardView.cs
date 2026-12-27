using System;
using Corpanimente.Content;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Corpanimente.Presentation.Battle
{
    /// <summary>One card on the screen. It can be dragged, but it never decides where a card may go.</summary>
    public sealed class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image image;
        [SerializeField] private Image frameImage;
        [SerializeField] private Image typeIconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private CardShake shake;
        [SerializeField, Range(0f, 1f)] private float waitingAlpha = 0.5f;

        [SerializeField] private Sprite soulFrame;
        [SerializeField] private Sprite bodyFrame;
        [SerializeField] private Sprite mindFrame;
        [SerializeField] private Sprite attackIcon;
        [SerializeField] private Sprite defenseIcon;
        [SerializeField] private Sprite functionalIcon;

        // Null while the card cannot be dragged.
        private RectTransform dragLayer;

        // Where the card belongs. Set only while the card is away: dragged or waiting.
        private Transform home;
        private int homeIndex;

        private Vector3 grabOffset;
        private bool isWaiting;

        public CardInstance Card { get; private set; }
        public bool IsDragging { get; private set; }

        public void Bind(CardInstance card, CardData data)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));

            titleText.text = data != null ? data.DisplayName : card.Definition.Id;
            descriptionText.text = data != null ? data.Description : string.Empty;
            frameImage.sprite = GetFrame(card.Owner.Type);
            typeIconImage.sprite = GetTypeIcon(card.Category);
            ShowIllustration(data != null ? data.Illustration : null);

            RefreshValues();
        }

        // Read dynamic card values without changing the battle rules.
        public void RefreshValues()
        {
            if (!(Card is BaseCard baseCard))
            {
                return;
            }

            EngineState engine = baseCard.Engine;

            if (engine != null)
            {
                if (engine.IsStalled)
                {
                    string unit = engine.StallTurnsLeft == 1 ? "turn" : "turns";
                    descriptionText.text =
                        $"Stalled\n{engine.StallTurnsLeft} {unit}";
                }
                else
                {
                    descriptionText.text =
                        $"Gear\n{engine.Gear}/{engine.MaxGear}";
                }

                return;
            }

            FibonacciState fibonacci = baseCard.Fibonacci;

            if (fibonacci != null)
            {
                descriptionText.text =
                    $"DMG {fibonacci.Damage}\nLimit {fibonacci.Limit}";
            }
        }

        // The order is the place of the card in its turn; a later card starts later.
        public void PlayTriggered(int order)
        {
            if (CanShake())
            {
                shake.PlayTriggered(order);
            }
        }

        public void PlayTriggerFailed(int order)
        {
            if (CanShake())
            {
                shake.PlayFailed(order);
            }
        }

        // A dragged card moves to this layer, so it is drawn in front of the slots and the hand.
        public void EnableDragging(RectTransform layer)
        {
            if (layer == null)
            {
                throw new ArgumentNullException(nameof(layer));
            }

            dragLayer = layer;
        }

        public void DisableDragging()
        {
            if (IsDragging)
            {
                ReturnHome();
            }

            dragLayer = null;
        }

        // The command was accepted, but the turn is still running: wait where the card was dropped.
        public void WaitOn(Transform area)
        {
            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            if (!IsDragging)
            {
                throw new InvalidOperationException("Only a dragged card can wait on an area.");
            }

            IsDragging = false;
            isWaiting = true;
            canvasGroup.alpha = waitingAlpha;
            canvasGroup.blocksRaycasts = true;
            CenterIn(area);
        }

        // Ends a drag or a wait. Does nothing to the position of a card that is already home.
        public void ReturnHome()
        {
            IsDragging = false;
            isWaiting = false;
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;

            if (home == null)
            {
                return;
            }

            CenterIn(home);

            // Other cards may have left while this one was away.
            transform.SetSiblingIndex(Mathf.Min(homeIndex, home.childCount - 1));
            home = null;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (dragLayer == null || isWaiting || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (!TryGetWorldPoint(eventData.pressPosition, eventData, out Vector3 grabPoint))
            {
                return;
            }

            // The player moves the card now, so it must be straight and stay straight.
            shake.Stop();

            grabOffset = transform.position - grabPoint;
            home = transform.parent;
            homeIndex = transform.GetSiblingIndex();
            IsDragging = true;

            // The card is under the pointer; without this it would hide the slot from the drop.
            canvasGroup.blocksRaycasts = false;
            transform.SetParent(dragLayer, false);
            FollowPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsDragging)
            {
                FollowPointer(eventData);
            }
        }

        // OnDrop of the target runs before this. If the card already waits there, the drag is over.
        public void OnEndDrag(PointerEventData eventData)
        {
            if (IsDragging)
            {
                ReturnHome();
            }
        }

        // An Image without a sprite draws a white box, so it is switched off.
        private void ShowIllustration(Sprite illustration)
        {
            image.sprite = illustration;
            image.enabled = illustration != null;
        }

        private Sprite GetFrame(CharacterType owner)
        {
            switch (owner)
            {
                case CharacterType.Soul:
                    return soulFrame;
                case CharacterType.Body:
                    return bodyFrame;
                case CharacterType.Mind:
                    return mindFrame;
                default:
                    throw new ArgumentOutOfRangeException(nameof(owner), owner, "This owner has no card frame.");
            }
        }

        private Sprite GetTypeIcon(CardCategory category)
        {
            switch (category)
            {
                case CardCategory.Attack:
                    return attackIcon;
                case CardCategory.Defense:
                    return defenseIcon;
                case CardCategory.Functional:
                    return functionalIcon;
                default:
                    throw new ArgumentOutOfRangeException(nameof(category), category, "This category has no card icon.");
            }
        }

        // A card that is away from its slot does not shake.
        private bool CanShake()
        {
            return !IsDragging && !isWaiting;
        }

        private void FollowPointer(PointerEventData eventData)
        {
            if (TryGetWorldPoint(eventData.position, eventData, out Vector3 pointer))
            {
                transform.position = pointer + grabOffset;
            }
        }

        private bool TryGetWorldPoint(Vector2 screenPoint, PointerEventData eventData, out Vector3 worldPoint)
        {
            return RectTransformUtility.ScreenPointToWorldPointInRectangle(
                dragLayer, screenPoint, eventData.pressEventCamera, out worldPoint);
        }

        // A layout group changes the anchors of its children, so they are set again for a slot.
        private void CenterIn(Transform parent)
        {
            var rectTransform = (RectTransform)transform;
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
        }
    }
}