using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deeploration.HelmMenu
{
    /// <summary>
    /// Riga del menu: voce semplice, oppure etichetta e valore (scelta, barra, interruttore) se <c>value</c> è assegnato.
    /// Passare il mouse la seleziona, così mouse e tastiera condividono la stessa unica voce evidenziata.
    /// </summary>
    public sealed class MenuRow : Selectable, ISubmitHandler, IPointerClickHandler, IPointerMoveHandler
    {
        [SerializeField] private TMP_Text label;
        [Tooltip("Solo righe di impostazione: testo del valore.")]
        [SerializeField] private TMP_Text value;
        [Tooltip("Riquadro del valore, con le frecce. Clic sulla metà sinistra = indietro, sulla destra = avanti.")]
        [SerializeField] private RectTransform valueBox;
        [Tooltip("Barra piena dietro la voce selezionata.")]
        [SerializeField] private Image fill;
        [Tooltip("Bordo della sezione attiva in Settings.")]
        [SerializeField] private Image activeMark;
        [SerializeField] private Color ink = new(1f, 0.69f, 0.25f);
        [SerializeField] private Color inkOnFill = new(0.04f, 0.03f, 0.015f);
        [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.35f;

        private Func<string> readValue;

        /// <summary>Invio o clic sulla voce.</summary>
        public event Action Submitted;
        /// <summary>Freccia destra (+1) o sinistra (-1), anche col mouse sul valore.</summary>
        public event Action<int> Stepped;

        public void SetLabel(string text) => label.text = text;

        /// <summary>Collega la riga a un'impostazione: come leggerla e come cambiarla di un passo.</summary>
        public void Bind(Func<string> read, Action<int> step)
        {
            readValue = read;
            Stepped += step;
            RefreshValue();
        }

        public void RefreshValue()
        {
            if (value != null && readValue != null) value.text = readValue();
        }

        public void SetActiveMark(bool on)
        {
            if (activeMark != null) activeMark.enabled = on;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!IsInteractable()) return;
            if (value != null) Step(1);
            else Submitted?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !IsInteractable()) return;
            if (value == null)
            {
                Submitted?.Invoke();
                return;
            }
            if (!RectTransformUtility.RectangleContainsScreenPoint(valueBox, eventData.position, eventData.pressEventCamera)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(valueBox, eventData.position, eventData.pressEventCamera, out Vector2 point);
            Step(point.x < valueBox.rect.center.x ? -1 : 1);
        }

        // Sul movimento e non sull'ingresso: una schermata che compare sotto il mouse fermo non ruba la selezione alla tastiera.
        public void OnPointerMove(PointerEventData eventData)
        {
            if (eventData.delta != Vector2.zero && IsInteractable() && eventData.selectedObject != gameObject) Select();
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Step(-1);
            else if (eventData.moveDir == MoveDirection.Right) Step(1);
            else base.OnMove(eventData);
        }

        private void Step(int direction)
        {
            Stepped?.Invoke(direction);
            RefreshValue();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (label == null || fill == null) return;
            bool lit = state == SelectionState.Selected || state == SelectionState.Pressed;
            fill.enabled = lit;
            Color text = lit ? inkOnFill : ink;
            if (state == SelectionState.Disabled) text.a = disabledAlpha;
            label.color = text;
        }
    }
}
