using System;
using Core.Diagram;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public enum NodeSelectionState { None, Selected, AssociationOrigin }

    public class ClassNodeUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerDownHandler, IPointerClickHandler, IDropHandler
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text _classNameText;
        [SerializeField] private TMP_InputField _classNameInput;
        [SerializeField] private RectTransform _headerDragArea;
        [SerializeField] private Transform _methodsContainer;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _lockIndicator;

        [Header("Colors / Visuals")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _lockedColor = new Color(0.90f, 0.91f, 0.93f, 1f);
        [SerializeField] private Color _selectedColor = new Color(0.87f, 0.93f, 0.99f, 1f);
        [SerializeField] private Color _borderColor = new Color(0.76f, 0.81f, 0.87f, 1f);
        [SerializeField] private Color _selectedOutlineColor = new Color(0.24f, 0.52f, 0.88f, 1f);
        [SerializeField] private Color _associationOriginColor = new Color(1f, 0.90f, 0.50f, 1f); // amber

        [Header("Delete UI")]
        [SerializeField] private Button _deleteButton;

        private RectTransform _rectTransform;
        private Canvas _canvas;
        private Outline _outline;
        private TMP_FontAsset _font;
        private NodeSelectionState _selectionState;
        private bool _isEditingName;
        private Func<bool> _canModifyProvider;
        public void SetCanModifyProvider(Func<bool> provider) => _canModifyProvider = provider;
        private bool CanInteract() => _canModifyProvider == null || _canModifyProvider();

        public ClassNode Node { get; private set; }
        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = GetComponent<RectTransform>());

        public event Action<ClassNodeUI> OnNodeClicked;
        public event Action<ClassNodeUI, string> OnRenameRequested;
        public event Action<ClassNodeUI, MethodData> OnRemoveMethodRequested;
        public event Action<ClassNodeUI, MethodData> OnMethodDropped;
        public event Action<ClassNodeUI> OnDeleteRequested;

        public bool CanRename => Node != null && !Node.IsLocked && CanInteract();
        public NodeSelectionState SelectionState => _selectionState;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();

            if (_headerDragArea == null)
            {
                var headerObj = transform.Find("Header_DragArea");
                if (headerObj != null) _headerDragArea = headerObj as RectTransform;
            }

            if (_classNameText == null)
            {
                var textObj = transform.Find("Header_DragArea/Text_ClassName");
                if (textObj != null) _classNameText = textObj.GetComponent<TMP_Text>();
            }
            _font = _classNameText != null ? _classNameText.font : null;

            if (_classNameInput == null)
            {
                var inputObj = transform.Find("Header_DragArea/Input_ClassName");
                if (inputObj != null) _classNameInput = inputObj.GetComponent<TMP_InputField>();
            }

            if (_classNameInput != null)
            {
                _classNameInput.onEndEdit.RemoveListener(HandleInputEndEdit);
                _classNameInput.onEndEdit.AddListener(HandleInputEndEdit);
            }

            if (_methodsContainer == null)
            {
                var containerObj = transform.Find("Methods_Container");
                if (containerObj != null) _methodsContainer = containerObj;
            }

            if (_backgroundImage == null)
            {
                _backgroundImage = GetComponent<Image>();
            }

            if (_lockIndicator == null)
            {
                var lockObj = transform.Find("Header_DragArea/Lock_Indicator");
                if (lockObj != null) _lockIndicator = lockObj.GetComponent<Image>();
            }

            _outline = GetComponent<Outline>() ?? gameObject.AddComponent<Outline>();
            if (_outline != null)
            {
                // Borda discreta sempre visível: sem ela a classe branca se confunde
                // com o fundo claro do diagrama.
                _outline.effectColor = _borderColor;
                _outline.effectDistance = new Vector2(1.5f, -1.5f);
                _outline.enabled = true;
            }

            if (_deleteButton == null)
            {
                var deleteObj = transform.Find("Header_DragArea/Btn_Delete") ?? transform.Find("Btn_Delete");
                if (deleteObj != null) _deleteButton = deleteObj.GetComponent<Button>();
            }

            if (_deleteButton == null)
            {
                _deleteButton = CreateDeleteButton();
            }

            if (_deleteButton != null)
            {
                _deleteButton.onClick.RemoveListener(HandleDeleteClicked);
                _deleteButton.onClick.AddListener(HandleDeleteClicked);
            }
        }

        private Button CreateDeleteButton()
        {
            var buttonGo = new GameObject(
                "Btn_Delete",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));

            var rect = buttonGo.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-6f, -6f);
            rect.sizeDelta = new Vector2(18f, 18f);
            rect.SetAsLastSibling();

            // O nó usa VerticalLayoutGroup; ignoreLayout mantém o "X" sobreposto
            // no cabeçalho em vez de participar do fluxo de métodos.
            var layoutElement = buttonGo.GetComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var image = buttonGo.GetComponent<Image>();
            image.color = new Color(0.87f, 0.25f, 0.25f, 0.9f);
            image.raycastTarget = true;

            var button = buttonGo.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.87f, 0.25f, 0.25f, 0.9f);
            colors.highlightedColor = new Color(0.95f, 0.33f, 0.33f, 1f);
            colors.pressedColor = new Color(0.70f, 0.15f, 0.15f, 1f);
            button.colors = colors;

            var labelGo = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));

            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var label = labelGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null)
            {
                label.font = TMP_Settings.defaultFontAsset;
            }
            label.text = "×";
            label.fontSize = 13f;
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            return button;
        }

        private void OnDestroy()
        {
            if (_classNameInput != null)
            {
                _classNameInput.onEndEdit.RemoveListener(HandleInputEndEdit);
            }

            if (_deleteButton != null)
            {
                _deleteButton.onClick.RemoveListener(HandleDeleteClicked);
            }
        }

        public void Bind(ClassNode node)
        {
            Node = node;
            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            if (Node == null) return;

            if (_classNameText != null)
            {
                _classNameText.text = Node.Name;
            }

            if (_classNameInput != null)
            {
                // Não sobrescreve o que o jogador está digitando.
                if (!_isEditingName) _classNameInput.text = Node.Name;
                _classNameInput.interactable = !Node.IsLocked && CanInteract();
            }

            UpdateLockVisuals();
            UpdateMethodsDisplay();
        }

        public void SetSelectionState(NodeSelectionState state)
        {
            _selectionState = state;
            UpdateLockVisuals();
        }

        private void UpdateLockVisuals()
        {
            if (_backgroundImage != null)
            {
                switch (_selectionState)
                {
                    case NodeSelectionState.AssociationOrigin:
                        _backgroundImage.color = _associationOriginColor;
                        break;
                    case NodeSelectionState.Selected:
                        _backgroundImage.color = _selectedColor;
                        transform.SetAsLastSibling();
                        break;
                    default:
                        _backgroundImage.color = (Node != null && Node.IsLocked) ? _lockedColor : _normalColor;
                        break;
                }
            }

            if (_lockIndicator != null)
            {
                _lockIndicator.gameObject.SetActive(Node != null && Node.IsLocked);
            }

            if (_deleteButton != null)
            {
                _deleteButton.gameObject.SetActive(Node != null && !Node.IsLocked);
            }

            if (_outline != null)
            {
                bool isSelected = _selectionState == NodeSelectionState.Selected;
                _outline.enabled = true;
                _outline.effectColor = isSelected ? _selectedOutlineColor : _borderColor;
                _outline.effectDistance = isSelected ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);
            }
        }

        private void UpdateMethodsDisplay()
        {
            if (_methodsContainer == null || Node == null) return;

            // Desativa antes de destruir: Destroy é assíncrono em Play Mode e os
            // filhos antigos não podem conviver com os novos por um frame.
            for (int i = _methodsContainer.childCount - 1; i >= 0; i--)
            {
                var child = _methodsContainer.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            const float rowHeight = 24f;
            const float rowSpacing = 3f;
            const float containerPadding = 10f;

            // O nó raiz usa ContentSizeFitter, então o container precisa de uma
            // altura preferida que acompanhe a quantidade de métodos.
            var containerLayout = _methodsContainer.GetComponent<LayoutElement>();
            if (containerLayout != null)
            {
                containerLayout.preferredHeight = Mathf.Max(
                    60f,
                    containerPadding + Node.Methods.Count * (rowHeight + rowSpacing));
            }

            foreach (var method in Node.Methods)
            {
                if (method == null) continue;

                // Image e TextMeshProUGUI não podem viver no mesmo GameObject
                // (ambos derivam de Graphic, que é DisallowMultipleComponent).
                // O texto fica num filho; o Image do pai recebe os cliques.
                var methodGo = new GameObject(
                    $"Method_{method.Name}",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
                methodGo.transform.SetParent(_methodsContainer, false);

                var layout = methodGo.GetComponent<LayoutElement>();
                layout.minHeight = rowHeight;
                layout.preferredHeight = rowHeight;

                var bg = methodGo.GetComponent<Image>();
                bg.color = new Color(1f, 1f, 1f, 0.01f);
                bg.raycastTarget = true;

                var btn = methodGo.GetComponent<Button>();
                var btnColors = btn.colors;
                btnColors.normalColor = new Color(1f, 1f, 1f, 0.01f);
                btnColors.highlightedColor = new Color(0.86f, 0.93f, 1f, 0.75f);
                btnColors.pressedColor = new Color(0.74f, 0.86f, 1f, 0.85f);
                btnColors.disabledColor = new Color(1f, 1f, 1f, 0.01f);
                btn.colors = btnColors;
                btn.targetGraphic = bg;
                btn.interactable = !Node.IsLocked && CanInteract();

                var labelGo = new GameObject(
                    "Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(methodGo.transform, false);
                var labelRect = labelGo.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(8f, 0f);
                labelRect.offsetMax = new Vector2(-4f, 0f);

                var text = labelGo.GetComponent<TextMeshProUGUI>();
                if (_font != null) text.font = _font;
                text.text = $"+ {method.Name}()";
                text.fontSize = 12f;
                text.color = Node.IsLocked
                    ? new Color(0.55f, 0.55f, 0.60f, 1f)
                    : new Color(0.18f, 0.22f, 0.32f, 1f);
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.raycastTarget = false;

                var capturedMethod = method;
                btn.onClick.AddListener(() =>
                {
                    if (Node == null || Node.IsLocked || !CanInteract()) return;

                    // O Button intercepta o clique antes do IPointerClickHandler do
                    // nó, então ele mesmo seleciona a classe quando necessário.
                    // Remover método exige que a classe já esteja selecionada.
                    if (_selectionState != NodeSelectionState.Selected)
                    {
                        OnNodeClicked?.Invoke(this);
                        return;
                    }

                    OnRemoveMethodRequested?.Invoke(this, capturedMethod);
                });
            }
        }

        private void HandleDeleteClicked()
        {
            if (Node != null && !Node.IsLocked && CanInteract())
            {
                OnDeleteRequested?.Invoke(this);
            }
        }

        public void BeginEditName()
        {
            if (!CanRename || _classNameInput == null) return;

            _isEditingName = true;
            _classNameInput.gameObject.SetActive(true);
            _classNameInput.text = Node.Name;
            _classNameInput.interactable = true;

            if (_classNameText != null)
            {
                _classNameText.gameObject.SetActive(false);
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_classNameInput.gameObject);
            }
            _classNameInput.Select();
            _classNameInput.ActivateInputField();
        }

        public void EndEditName()
        {
            _isEditingName = false;

            if (_classNameInput != null && _classNameText != null)
            {
                _classNameInput.gameObject.SetActive(false);
                _classNameText.gameObject.SetActive(true);
            }
            UpdateDisplay();
        }

        private void HandleInputEndEdit(string newName)
        {
            if (Node != null && !string.IsNullOrWhiteSpace(newName))
            {
                string trimmed = newName.Trim();
                if (!string.Equals(trimmed, Node.Name, StringComparison.Ordinal))
                {
                    OnRenameRequested?.Invoke(this, trimmed);
                }
            }

            EndEditName();
        }

        /// <summary>
        /// Converte a posição do clique para o espaço de um RectTransform.
        /// Usamos geometria em vez de pointerPress: o nó pode ser o alvo do clique
        /// mesmo quando o EventSystem não encontra outro IPointerDownHandler.
        /// </summary>
        private bool IsPointInside(RectTransform rect, PointerEventData eventData)
        {
            if (rect == null || eventData == null) return false;

            var canvas = _canvas != null ? _canvas : GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (eventData.pressEventCamera ?? canvas.worldCamera)
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, cam, out var local))
                return false;

            var bounds = rect.rect;
            return local.x >= bounds.xMin && local.x <= bounds.xMax &&
                   local.y >= bounds.yMin && local.y <= bounds.yMax;
        }

        private bool IsClickOnHeader(PointerEventData eventData)
        {
            if (eventData == null) return false;
            if (IsPointInside(_headerDragArea, eventData)) return true;

            var pressed = eventData.pointerPress != null ? eventData.pointerPress : eventData.rawPointerPress;
            return pressed != null && _headerDragArea != null &&
                   (pressed.transform == _headerDragArea || pressed.transform.IsChildOf(_headerDragArea));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Garante que este nó seja o pointerPress do EventSystem, para que
            // OnPointerClick seja chamado quando o jogador clicar no cabeçalho.
        }

        private bool IsClickOnMethodRow(PointerEventData eventData)
        {
            var pressed = eventData.pointerPress != null ? eventData.pointerPress : eventData.rawPointerPress;
            return _methodsContainer != null && pressed != null && pressed.transform.IsChildOf(_methodsContainer);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && IsClickOnMethodRow(eventData))
            {
                // Quando a classe ainda não está selecionada, o clique no método
                // apenas a seleciona (o botão da linha não remove nada nesse caso).
                // Já selecionada, o botão remove o método e evitamos o toggle.
                if (_selectionState != NodeSelectionState.Selected && CanInteract())
                    OnNodeClicked?.Invoke(this);
                return;
            }

            if (eventData != null && CanRename &&
                _selectionState != NodeSelectionState.AssociationOrigin &&
                IsClickOnHeader(eventData) && eventData.clickCount >= 2)
            {
                BeginEditName();
                return;
            }

            OnNodeClicked?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if(Node == null) return;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if(Node == null) return;
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            float scaleFactor = _canvas != null ? _canvas.scaleFactor : 1f;
            RectTransform.anchoredPosition += eventData.delta / scaleFactor;

            ClampPositionToDiagramBounds();
        }

        private void ClampPositionToDiagramBounds()
        {
            if (_rectTransform == null || !(_rectTransform.parent is RectTransform parentRect)) return;

            Vector2 parentSize = parentRect.rect.size;
            if (parentSize.x <= 0f || parentSize.y <= 0f) return;

            Vector2 nodeSize = _rectTransform.rect.size;
            Vector2 pivot = _rectTransform.pivot;
            Vector2 pos = _rectTransform.anchoredPosition;

            float minX = nodeSize.x * pivot.x;
            float maxX = parentSize.x - (nodeSize.x * (1f - pivot.x));

            float maxY = -nodeSize.y * pivot.y;
            float minY = -(parentSize.y - (nodeSize.y * (1f - pivot.y)));

            if (maxX >= minX) pos.x = Mathf.Clamp(pos.x, minX, maxX);
            if (maxY >= minY) pos.y = Mathf.Clamp(pos.y, minY, maxY);

            _rectTransform.anchoredPosition = pos;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (eventData == null || Node == null) return;
            var card = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<MethodCardUI>() : null;
            if (card != null && card.Method != null)
            {
                OnMethodDropped?.Invoke(this, card.Method);
            }
        }
    }
}
