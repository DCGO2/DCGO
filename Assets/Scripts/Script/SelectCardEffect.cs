using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Photon.Pun;
using System;

public class SelectCardEffect : MonoBehaviourPunCallbacks
{
    public void SetUp(
        Func<CardSource, bool> canTargetCondition,
        Func<List<CardSource>, CardSource, bool> canTargetCondition_ByPreSelecetedList,
        Func<List<CardSource>, bool> canEndSelectCondition,
        Func<bool> canNoSelect,
        Func<CardSource, IEnumerator> selectCardCoroutine,
        Func<List<CardSource>, IEnumerator> afterSelectCardCoroutine,
        string message,
        int maxCount,
        bool canEndNotMax,
        bool isShowOpponent,
        Mode mode,
        Root root,
        List<CardSource> customRootCardList,
        bool canLookReverseCard,
        Player selectPlayer,
        ICardEffect cardEffect)
    {
        if (_activationDepth > 0)
        {
            _suspendedSelections.Push(new SelectionState(this));
        }

        _canTargetCondition = canTargetCondition;
        _canTargetCondition_ByPreSelecetedList = canTargetCondition_ByPreSelecetedList;
        _canEndSelectCondition = canEndSelectCondition;
        _canNoSelect = canNoSelect;
        _selectCardCoroutine = selectCardCoroutine;
        _afterSelectCardCoroutine = afterSelectCardCoroutine;
        _message = message;
        _maxCount = maxCount;
        _canEndNotMax = canEndNotMax;
        _isShowOpponent = isShowOpponent;
        _mode = mode;
        _root = root;
        _customRootCardList = customRootCardList;
        _canLookReverseCard = canLookReverseCard;
        _selectPlayer = selectPlayer;
        _cardEffect = cardEffect;

        _isLocal = false;
        _customMessage = null;
        _customMessage_Enemy = null;
        _customMessage_ShowCard = null;
        _customCountText = null;
        _showReverseCard = true;
        _showCard = true;
        _isDigiXros = false;
        _isAssembly = false;
        _isDeckBottom = false;
        _isDeckTop = false;
        _preserveCardOrder = false;
        _preserveOrderWithinGroups = false;
        _notAddLog = false;
        _isSecurity = false;
        _allowFaceDown = false;

        _skillInfos = new List<SkillInfo>();
        _highlightCards = new Dictionary<CardSource, string>();

        _afterSelectIndexCoroutine = null;
    }

    // Tags a specific candidate card instance with a custom label (e.g. "Trashed Card") independent of the
    // reactive-effect-waiting detection below - useful when a card's own coroutine already knows exactly which
    // instance it just moved (e.g. trashed) and wants to distinguish it from other copies of the same card.
    public void SetHighlightCard(CardSource card, string label)
    {
        if (card == null) return;
        _highlightCards[card] = label;
    }

    public void SetIsLocal()
    {
        _isLocal = true;
    }

    public void SetIsDeckBottom()
    {
        _isDeckBottom = true;
    }

    public void SetIsDeckTop()
    {
        _isDeckTop = true;
    }

    public void SetPreserveCardOrder()
    {
        _preserveCardOrder = true;
    }

    public void SetPreserveOrderWithinGroups()
    {
        _preserveOrderWithinGroups = true;
    }

    public void SetNotShowCard()
    {
        _showCard = false;
    }

    public void SetNotAddLog()
    {
        _notAddLog = true;
    }

    public void SetDigiXros()
    {
        _isDigiXros = true;
    }

    public void SetAssembly()
    {
        _isAssembly = true;
    }

    public void SetIsSecurity()
    {
        _isSecurity = true;
    }

    public void SetUseFaceDown()
    {
        _allowFaceDown = true;
    }
    public void SetUpSkillInfos(List<SkillInfo> skillInfos)
    {
        _skillInfos = skillInfos.Clone();
    }

    public void SetReducedCostTuple((int reduceCost, Func<CardSource, bool> reduceCostCardCondition)? reduceCostTuple)
    {
        _reduceCostTuple = reduceCostTuple;
    }

    public void SetFixedCostTuple((int fixedCost, Func<CardSource, bool> fixedCostCardCondition)? fixedCostTuple)
    {
        _fixedCostTuple = fixedCostTuple;
    }

    public void SetUpCustomMessage(string CustomMessage, string CustomMessage_Enemy)
    {
        _customMessage = CustomMessage;
        _customMessage_Enemy = CustomMessage_Enemy;
    }

    public void SetUpCustomMessage_ShowCard(string CustomMessage_ShowCard)
    {
        _customMessage_ShowCard = CustomMessage_ShowCard;
    }

    public void SetUpCustomCountText(string CustomCountText)
    {
        _customCountText = CustomCountText;
    }

    public void SetShowReverseCard()
    {
        _showReverseCard = false;
    }

    Func<CardSource, bool> _canTargetCondition = null;
    Func<List<CardSource>, CardSource, bool> _canTargetCondition_ByPreSelecetedList = null;
    Func<List<CardSource>, bool> _canEndSelectCondition = null;
    Func<bool> _canNoSelect = null;

    List<CardSource> _targetCards = new List<CardSource>();

    Func<CardSource, IEnumerator> _selectCardCoroutine = null;

    Func<List<CardSource>, IEnumerator> _afterSelectCardCoroutine = null;

    string _message = "";

    int _maxCount = 0;

    bool _canEndNotMax = false;

    bool _isShowOpponent = false;

    bool _canLookReverseCard = false;

    List<CardSource> _customRootCardList { get; set; } = new List<CardSource>();

    Player _selectPlayer = null;
    ICardEffect _cardEffect = null;

    bool _isLocal = false;
    bool _showReverseCard = true;
    bool _showCard = true;
    bool _notAddLog = false;
    bool _isDigiXros = false;
    bool _isAssembly = false;
    bool _isSecurity = false;
    bool _allowFaceDown = false;
    (int reduceCost, Func<CardSource, bool> reduceCostCardCondition)? _reduceCostTuple = null;
    (int fixedCost, Func<CardSource, bool> fixedCostCardCondition)? _fixedCostTuple = null;

    // Tracks overlapping selection activations.
    private int _activationDepth = 0;

    // Stores previous selection states while nested selections are active.
    private readonly Stack<SelectionState> _suspendedSelections =
        new Stack<SelectionState>();

    public enum Mode
    {
        AddHand,
        Discard,
        // PutLibraryTop,
        // PutLibraryBottom,
        Custom,
    }

    private class SelectionState
    {
        private Func<CardSource, bool> _canTargetCondition;
        private Func<List<CardSource>, CardSource, bool> _canTargetCondition_ByPreSelecetedList;
        private Func<List<CardSource>, bool> _canEndSelectCondition;
        private Func<bool> _canNoSelect;

        private List<CardSource> _targetCards;

        private Func<CardSource, IEnumerator> _selectCardCoroutine;
        private Func<List<CardSource>, IEnumerator> _afterSelectCardCoroutine;

        private string _message;
        private int _maxCount;
        private bool _canEndNotMax;
        private bool _isShowOpponent;
        private bool _canLookReverseCard;

        private List<CardSource> _customRootCardList;
        private Player _selectPlayer;
        private ICardEffect _cardEffect;

        private bool _isLocal;
        private bool _showReverseCard;
        private bool _showCard;
        private bool _notAddLog;
        private bool _isDigiXros;
        private bool _isAssembly;
        private bool _isSecurity;
        private bool _allowFaceDown;

        private (int reduceCost, Func<CardSource, bool> reduceCostCardCondition)? _reduceCostTuple;
        private (int fixedCost, Func<CardSource, bool> fixedCostCardCondition)? _fixedCostTuple;

        private Mode _mode;
        private Root _root;

        private bool _isDeckBottom;
        private bool _isDeckTop;
        private bool _preserveCardOrder;
        private bool _preserveOrderWithinGroups;

        private string _customMessage;
        private string _customMessage_Enemy;
        private string _customMessage_ShowCard;
        private string _customCountText;

        private List<SkillInfo> _skillInfos;
        private List<int> _slectedInexesInList;
        private Func<List<int>, IEnumerator> _afterSelectIndexCoroutine;
        private Dictionary<CardSource, string> _highlightCards;

        public SelectionState(SelectCardEffect selection)
        {
            _canTargetCondition = selection._canTargetCondition;
            _canTargetCondition_ByPreSelecetedList = selection._canTargetCondition_ByPreSelecetedList;
            _canEndSelectCondition = selection._canEndSelectCondition;
            _canNoSelect = selection._canNoSelect;

            _targetCards = selection._targetCards;

            _selectCardCoroutine = selection._selectCardCoroutine;
            _afterSelectCardCoroutine = selection._afterSelectCardCoroutine;

            _message = selection._message;
            _maxCount = selection._maxCount;
            _canEndNotMax = selection._canEndNotMax;
            _isShowOpponent = selection._isShowOpponent;
            _canLookReverseCard = selection._canLookReverseCard;

            _customRootCardList = selection._customRootCardList;
            _selectPlayer = selection._selectPlayer;
            _cardEffect = selection._cardEffect;

            _isLocal = selection._isLocal;
            _showReverseCard = selection._showReverseCard;
            _showCard = selection._showCard;
            _notAddLog = selection._notAddLog;
            _isDigiXros = selection._isDigiXros;
            _isAssembly = selection._isAssembly;
            _isSecurity = selection._isSecurity;
            _allowFaceDown = selection._allowFaceDown;

            _reduceCostTuple = selection._reduceCostTuple;
            _fixedCostTuple = selection._fixedCostTuple;

            _mode = selection._mode;
            _root = selection._root;

            _isDeckBottom = selection._isDeckBottom;
            _isDeckTop = selection._isDeckTop;
            _preserveCardOrder = selection._preserveCardOrder;
            _preserveOrderWithinGroups = selection._preserveOrderWithinGroups;

            _customMessage = selection._customMessage;
            _customMessage_Enemy = selection._customMessage_Enemy;
            _customMessage_ShowCard = selection._customMessage_ShowCard;
            _customCountText = selection._customCountText;

            _skillInfos = selection._skillInfos;
            _slectedInexesInList = selection._slectedInexesInList;
            _afterSelectIndexCoroutine = selection._afterSelectIndexCoroutine;
            _highlightCards = selection._highlightCards;
        }

        public void Restore(SelectCardEffect selection)
        {
            selection._canTargetCondition = _canTargetCondition;
            selection._canTargetCondition_ByPreSelecetedList = _canTargetCondition_ByPreSelecetedList;
            selection._canEndSelectCondition = _canEndSelectCondition;
            selection._canNoSelect = _canNoSelect;

            selection._targetCards = _targetCards;

            selection._selectCardCoroutine = _selectCardCoroutine;
            selection._afterSelectCardCoroutine = _afterSelectCardCoroutine;

            selection._message = _message;
            selection._maxCount = _maxCount;
            selection._canEndNotMax = _canEndNotMax;
            selection._isShowOpponent = _isShowOpponent;
            selection._canLookReverseCard = _canLookReverseCard;

            selection._customRootCardList = _customRootCardList;
            selection._selectPlayer = _selectPlayer;
            selection._cardEffect = _cardEffect;

            selection._isLocal = _isLocal;
            selection._showReverseCard = _showReverseCard;
            selection._showCard = _showCard;
            selection._notAddLog = _notAddLog;
            selection._isDigiXros = _isDigiXros;
            selection._isAssembly = _isAssembly;
            selection._isSecurity = _isSecurity;
            selection._allowFaceDown = _allowFaceDown;

            selection._reduceCostTuple = _reduceCostTuple;
            selection._fixedCostTuple = _fixedCostTuple;

            selection._mode = _mode;
            selection._root = _root;

            selection._isDeckBottom = _isDeckBottom;
            selection._isDeckTop = _isDeckTop;
            selection._preserveCardOrder = _preserveCardOrder;
            selection._preserveOrderWithinGroups = _preserveOrderWithinGroups;

            selection._customMessage = _customMessage;
            selection._customMessage_Enemy = _customMessage_Enemy;
            selection._customMessage_ShowCard = _customMessage_ShowCard;
            selection._customCountText = _customCountText;

            selection._skillInfos = _skillInfos;
            selection._slectedInexesInList = _slectedInexesInList;
            selection._afterSelectIndexCoroutine = _afterSelectIndexCoroutine;
            selection._highlightCards = _highlightCards;
        }
    }

    Mode _mode;

    public enum Root
    {
        Library,
        Trash,
        Clock,
        Security,
        Custom,
        Hand,
        Recollection,
        Execution,
        DigivolutionCards,
        LinkedCards,
        None,
    }

    Root _root;
    bool _isDeckBottom = false;
    bool _isDeckTop = false;
    bool _preserveCardOrder = false;
    bool _preserveOrderWithinGroups = false;

    string _customMessage = null;
    string _customMessage_Enemy = null;
    string _customMessage_ShowCard = null;
    string _customCountText = null;

    List<SkillInfo> _skillInfos = new List<SkillInfo>();
    List<int> _slectedInexesInList = new List<int>();
    Func<List<int>, IEnumerator> _afterSelectIndexCoroutine = null;
    Dictionary<CardSource, string> _highlightCards = new Dictionary<CardSource, string>();

    public void SetUpAfterSelectIndexCoroutine(Func<List<int>, IEnumerator> AfterSelectIndexCoroutine)
    {
        _afterSelectIndexCoroutine = AfterSelectIndexCoroutine;
    }

    public virtual List<CardSource> RootCardList()
    {
        List<CardSource> RootCardList = new List<CardSource>();

        if (_customRootCardList == null)
        {
            switch (_root)
            {
                case Root.Library:
                    foreach (CardSource cardSource in _selectPlayer.LibraryCards)
                    {
                        RootCardList.Add(cardSource);
                    }
                    break;

                case Root.Trash:
                    foreach (CardSource cardSource in _selectPlayer.TrashCards)
                    {
                        RootCardList.Add(cardSource);
                    }
                    break;

                case Root.Security:
                    foreach (CardSource cardSource in _selectPlayer.SecurityCards)
                    {
                        RootCardList.Add(cardSource);
                    }
                    break;

                case Root.Recollection:
                    foreach (CardSource cardSource in _selectPlayer.LostCards)
                    {
                        RootCardList.Add(cardSource);
                    }
                    break;
            }
        }
        else
        {
            foreach (CardSource cardSource in _customRootCardList)
            {
                RootCardList.Add(cardSource);
            }
        }

        return RootCardList;
    }

    private bool CanSelectCard(CardSource cardSource)
    {
        
        if (_root != Root.Library && _root != Root.Security && _root != Root.DigivolutionCards && _root != Root.Custom)
        {
            if (cardSource.IsFlipped)
                return false;
        }

        if (_canTargetCondition != null)
        {
            if (_canTargetCondition(cardSource))
            {
                if (!_allowFaceDown)
                {
                    if (cardSource.IsFlipped)
                        return false;
                }

                return true;
            }
        }

        return false;
    }

    public bool active()
    {
        if (RootCardList().Count > 0)
        {
            if (_root != Root.Library && _root != Root.Security)
            {
                if (RootCardList().Count(CanSelectCard) > 0)
                {
                    return true;
                }
            }
            else
            {
                if (_root == Root.Library)
                    SetUseFaceDown();

                if(_root == Root.Security)
                {
                    if (_canLookReverseCard)
                        SetUseFaceDown();
                }

                return true;
            }
        }

        return false;
    }

    public virtual IEnumerator Activate()
    {
        _activationDepth++;

        bool oldIsSelecting = GManager.instance.turnStateMachine.IsSelecting;

        List<CardSource> handCards = new List<CardSource>();

        _targetCards = new List<CardSource>();

        _slectedInexesInList = new List<int>();

        bool oldIsActiveOutline_AttackingPermanent = false;

        if (GManager.instance.attackProcess.AttackingPermanent != null)
        {
            if (GManager.instance.attackProcess.AttackingPermanent.ShowingPermanentCard != null)
            {
                oldIsActiveOutline_AttackingPermanent = GManager.instance.attackProcess.AttackingPermanent.ShowingPermanentCard.Outline_Select.gameObject.activeSelf;
            }
        }

        foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players)
        {
            GManager.instance.turnStateMachine.OffFieldCardTarget(player);
            GManager.instance.turnStateMachine.OffHandCardTarget(player);
        }

        if (GManager.instance.attackProcess.AttackingPermanent != null)
        {
            if (GManager.instance.attackProcess.AttackingPermanent.ShowingPermanentCard != null)
            {
                GManager.instance.attackProcess.AttackingPermanent.ShowingPermanentCard.Outline_Select.gameObject.SetActive(oldIsActiveOutline_AttackingPermanent);
            }
        }

        if (_maxCount == 0)
        {
            _canNoSelect = () => true;
        }

        if (_root == Root.Security)
        {
            SetIsSecurity();
        }

        if (active())
        {
            if (_isSecurity)
            {
                GManager.instance.turnStateMachine.gameContext.IsSecurityLooking = true;
            }

            if (_selectPlayer.isYou)
            {
                if ((_isDeckBottom && ContinuousController.instance.autoDeckBottomOrder)
                || (_isDeckTop && ContinuousController.instance.autoDeckTopOrder))
                {
                    AutoSelect();
                }
                else
                {
                    List<int> targetCardIDs = new List<int>();

                    GManager.instance.turnStateMachine.IsSelecting = true;

                    #region Message Display

                    if (!string.IsNullOrEmpty(_customMessage))
                    {
                        GManager.instance.commandText.OpenCommandText(_customMessage, _isDigiXros, _isAssembly);
                    }
                    else
                    {
                        string message = "";

                        switch (_mode)
                        {
                            case Mode.AddHand:
                                message = "Select cards to add to your hand.";
                                break;

                            case Mode.Discard:
                                message = "Select cards to trash.";
                                break;

                            case Mode.Custom:
                                message = "Select cards.";
                                break;
                        }

                        if (!string.IsNullOrEmpty(message))
                        {
                            GManager.instance.commandText.OpenCommandText(message, _isDigiXros, _isAssembly);
                        }
                    }

                    #endregion

                    List<CardSource> RootCards = new List<CardSource>();

                    foreach (CardSource cardSource in RootCardList())
                    {
                        RootCards.Add(cardSource);
                    }

                    #region Sort

                    if (!_preserveCardOrder && (_root == Root.Library || _root == Root.Trash))
                    {
                        if (!_preserveOrderWithinGroups)
                        {
                            RootCards = DeckData.SortedCardsList(RootCards);
                        }

                        List<CardSource> matchConditionCards = new List<CardSource>();
                        List<CardSource> notMatchConditionCards = new List<CardSource>();

                        foreach (CardSource cardSource in RootCards)
                        {
                            if (CanSelectCard(cardSource))
                            {
                                matchConditionCards.Add(cardSource);
                            }
                            else
                            {
                                notMatchConditionCards.Add(cardSource);
                            }
                        }

                        RootCards = new List<CardSource>();

                        foreach (CardSource cardSource in matchConditionCards)
                        {
                            RootCards.Add(cardSource);
                        }

                        foreach (CardSource cardSource in notMatchConditionCards)
                        {
                            RootCards.Add(cardSource);
                        }
                    }

                    #endregion

                    #region Effect in progress/waiting to be activated

                    if (_cardEffect != null)
                    {
                        if (_cardEffect.EffectSourceCard != null)
                        {
                            if (_skillInfos.Count == 0)
                            {
                                if (CardEffectCommons.IsExistOnTrash(_cardEffect.EffectSourceCard) || CardEffectCommons.IsExistOnField(_cardEffect.EffectSourceCard))
                                {
                                    SkillInfo[] skillInfoArray = new SkillInfo[RootCards.Count];

                                    for (int i = 0; i < skillInfoArray.Length; i++)
                                    {
                                        if (0 <= i && i <= RootCards.Count - 1)
                                        {
                                            if (RootCards[i] == _cardEffect.EffectSourceCard)
                                            {
                                                ICardEffect cardEffect = new ChangeBaseDPClass();
                                                cardEffect.SetUpICardEffect("Effect Processing", null, RootCards[i]);

                                                skillInfoArray[i] = new SkillInfo(cardEffect, null, EffectTiming.None);
                                            }
                                            else
                                            {
                                                bool isCandidateActiveOnField(CardSource candidate)
                                                {
                                                    Permanent permanent = candidate.PermanentOfThisCard();
                                                    return permanent != null && permanent.TopCard == candidate;
                                                }

                                                if (GManager.instance.autoProcessing.executingMultipleSkills != null
                                                    && (CardEffectCommons.IsExistOnTrash(RootCards[i]) || isCandidateActiveOnField(RootCards[i])))
                                                {
                                                    bool isEffectWaiting(SkillInfo skillInfo)
                                                    {
                                                        if (skillInfo != null)
                                                        {
                                                            if (skillInfo.CardEffect != null)
                                                            {
                                                                if (skillInfo.CardEffect.EffectSourceCard != null)
                                                                {
                                                                    if (skillInfo.CardEffect.EffectSourceCard == RootCards[i])
                                                                    {
                                                                        return true;
                                                                    }
                                                                }
                                                            }
                                                        }

                                                        return false;
                                                    }

                                                    if (GManager.instance.autoProcessing.executingMultipleSkills.StackedSkillInfos.Count(isEffectWaiting) >= 1)
                                                    {
                                                        ICardEffect cardEffect = new ChangeBaseDPClass();
                                                        cardEffect.SetUpICardEffect("Effect Waiting", null, RootCards[i]);

                                                        skillInfoArray[i] = new SkillInfo(cardEffect, null, EffectTiming.None);
                                                    }
                                                }
                                            }
                                        }
                                    }

                                    _skillInfos = skillInfoArray.ToList();
                                }
                            }
                        }
                    }

                    #endregion

                    #region Caller-specified card highlight (e.g. "Trashed Card")

                    if (_highlightCards != null && _highlightCards.Count > 0)
                    {
                        if (_skillInfos.Count != RootCards.Count)
                        {
                            _skillInfos = new List<SkillInfo>(new SkillInfo[RootCards.Count]);
                        }

                        for (int i = 0; i < RootCards.Count; i++)
                        {
                            if (_highlightCards.TryGetValue(RootCards[i], out string highlightLabel))
                            {
                                ICardEffect highlightCardEffect = new ChangeBaseDPClass();
                                highlightCardEffect.SetUpICardEffect(highlightLabel, null, RootCards[i]);

                                _skillInfos[i] = new SkillInfo(highlightCardEffect, null, EffectTiming.None);
                            }
                        }
                    }

                    #endregion

                    GManager.instance.selectCardPanel._customCountText = _customCountText;

                    yield return StartCoroutine(GManager.instance.selectCardPanel.OpenSelectCardPanel(
                        Message: _message,
                        RootCardSources: RootCards,
                        _CanTargetCondition: CanSelectCard,
                        _CanTargetCondition_ByPreSelecetedList: _canTargetCondition_ByPreSelecetedList,
                        _CanEndSelectCondition: _canEndSelectCondition,
                        _MaxCount: _maxCount,
                        _CanEndNotMax: _canEndNotMax,
                        _CanNoSelect: _canNoSelect,
                        CanLookReverseCard: _canLookReverseCard,
                        skillInfos: _skillInfos,
                        root: _root));

                    foreach (CardSource selectedCard in GManager.instance.selectCardPanel.SelectedList)
                    {
                        targetCardIDs.Add(selectedCard.CardIndex);
                    }

                    foreach (int selectedIndex in GManager.instance.selectCardPanel.SelectedIndex)
                    {
                        _slectedInexesInList.Add(selectedIndex);
                    }

                    if (_isLocal)
                    {
                        SetTargetCardAndIndicies(_selectPlayer.PlayerID, targetCardIDs.ToArray(), _slectedInexesInList.ToArray());
                    }
                    else
                    {
                        photonView.RPC("SetTargetCardAndIndicies", RpcTarget.All, _selectPlayer.PlayerID, targetCardIDs.ToArray(), _slectedInexesInList.ToArray());
                    }

                   
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(_customMessage_Enemy))
                {
                    GManager.instance.commandText.OpenCommandText(_customMessage_Enemy, _isDigiXros, _isAssembly);
                }
                else
                {
                    GManager.instance.commandText.OpenCommandText("The opponent is selecting cards.", _isDigiXros, _isAssembly);
                }

                #region AI

                if (GManager.instance.IsAI)
                {
                    AutoSelect();
                }

                #endregion
            }

            void AutoSelect()
            {
                List<CardSource> ValidCards = new List<CardSource>();

                foreach (CardSource cardSource in RootCardList())
                {
                    if (CanSelectCard(cardSource))
                    {
                        ValidCards.Add(cardSource);
                    }
                }

                IList<int> indexList = Enumerable.Range(0, ValidCards.Count).ToList();

                if (ValidCards.Count >= _maxCount)
                {
                    for (int i = 0; i < 1000; i++)
                    {
                        List<int> GetIndexes = indexList.GetRandom(_maxCount).ToList();

                        List<CardSource> GetCards = new List<CardSource>();

                        foreach (int index in GetIndexes)
                        {
                            GetCards.Add(ValidCards[index]);
                        }

                        if (_canEndSelectCondition != null)
                        {
                            if (!_canEndSelectCondition(GetCards))
                            {
                                continue;
                            }
                        }

                        List<int> CardIDs = new List<int>();

                        foreach (CardSource cardSource in GetCards)
                        {
                            CardIDs.Add(cardSource.CardIndex);
                        }

                        if (GManager.instance.IsAI || _isLocal)
                        {
                            SetTargetCardAndIndicies(_selectPlayer.PlayerID, CardIDs.ToArray(), null);
                        }
                        else
                        {
                            photonView.RPC("SetTargetCardAndIndicies", RpcTarget.All, _selectPlayer.PlayerID, CardIDs.ToArray(), null);
                        }

                        break;
                    }
                }
            }

            yield return new WaitUntil(() => _selectPlayer.HasPlayerSelection());

            CardSelection cardSelection = _selectPlayer.DequeuePlayerSelection<CardSelection>();

            if (cardSelection != null && cardSelection.CardIDList != null)
            {
                _targetCards = new List<CardSource>();

                foreach (int cardID in cardSelection.CardIDList)
                {
                    _targetCards.Add(GManager.instance.turnStateMachine.gameContext.ActiveCardList[cardID]);
                }
            }

            yield return new WaitUntil(() => _selectPlayer.HasPlayerSelection());

            CardSelection indiciesSelection = _selectPlayer.DequeuePlayerSelection<CardSelection>();

            if (indiciesSelection != null && indiciesSelection.CardIDList != null)
            {
                _slectedInexesInList = new List<int>();

                foreach (int index in indiciesSelection.CardIDList)
                {
                    _slectedInexesInList.Add(index);
                }
            }

            GManager.instance.commandText.CloseCommandText();
            yield return new WaitWhile(() => GManager.instance.commandText.gameObject.activeSelf);

            #region Show selected card

            if (_targetCards.Count > 0 && _showCard)
            {
                if (_targetCards.Count((cardSource) => cardSource.IsFlipped) > 0 && !_showReverseCard)
                {
                    //表示しない
                }
                else
                {
                    if (_isShowOpponent || (_selectPlayer.isYou && _targetCards.Count((cardSource) => cardSource.Owner == _selectPlayer) > 0))
                    {
                        if (!string.IsNullOrEmpty(_customMessage_ShowCard))
                        {
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_targetCards, _customMessage_ShowCard, true, true));
                        }
                        else
                        {
                            switch (_mode)
                            {
                                case Mode.AddHand:
                                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_targetCards, "Cards added to hand", true, true));
                                    break;

                                case Mode.Discard:
                                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_targetCards, "Cards put on the trash", true, true));
                                    break;

                                case Mode.Custom:
                                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_targetCards, "Selected Cards", true, true));
                                    break;
                            }
                        }
                    }
                }
            }

            #endregion

            Hashtable hashtable = CardEffectCommons.CardEffectHashtable(_cardEffect);

            string log = "";

            if (_mode == Mode.AddHand)
            {
                log += $"\nCard{Utils.PluralFormSuffix(_targetCards.Count)} added to hand:";
            }
            else if (_mode == Mode.AddHand)
            {
                log += $"\nTrash Card{Utils.PluralFormSuffix(_targetCards.Count)}:";
            }
            else
            {
                log += $"\nSelected Card{Utils.PluralFormSuffix(_targetCards.Count)}:";
            }

            if (_root == Root.Library)
            {
                //yield return ContinuousController.instance.StartCoroutine(CardObjectController.Shuffle(_selectPlayer));
            }

            foreach (CardSource cardSource in _targetCards)
            {
                log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
            }

            switch (_mode)
            {
                case Mode.AddHand:
                    foreach (CardSource cardSource in _targetCards)
                    {
                        cardSource.SetFace();

                        if (cardSource.IsDigiEgg) yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryBottomCards(new List<CardSource> { cardSource }, cardEffect: _cardEffect));
                        else
                        {
                            if (cardSource.PermanentOfThisCard() != null)
                            {
                                if (cardSource.PermanentOfThisCard().DigivolutionCards.Contains(cardSource))
                                {
                                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(cardSource, cardSource.PermanentOfThisCard()));
                                }
                            }

                            handCards.Add(cardSource);
                        }
                    }
                    break;

                case Mode.Discard:
                    foreach (CardSource cardSource in _targetCards)
                    {
                        if (CardEffectCommons.IsExistOnHand(cardSource))
                        {
                            List<IDiscardHand> discardHands = _targetCards.Map(cardSource => new IDiscardHand(cardSource, hashtable));
                            yield return ContinuousController.instance.StartCoroutine(new IDiscardHands(discardHands, _cardEffect).DiscardHands());
                        }
                        else if (CardEffectCommons.IsExistLinked(cardSource))
                        {
                            yield return ContinuousController.instance.StartCoroutine(new ITrashLinkCards(
                                cardSource.PermanentOfThisCard(),
                                new List<CardSource> { cardSource },
                                _cardEffect).TrashLinkCards());
                        }
                        //After IsExistLinked, this would be digivolution cards, or topcard which should have been disbarred by selection condition. 
                        //ITrashDigiviolutionCards also refuses to do anything with a TopCard
                        else if (CardEffectCommons.IsExistOnBattleArea(cardSource))
                        {
                            yield return ContinuousController.instance.StartCoroutine(new ITrashDigivolutionCards(
                                cardSource.PermanentOfThisCard(), 
                                new List<CardSource> { cardSource }, 
                                _cardEffect).TrashDigivolutionCards());
                        }
                        else
                            yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
                    }
                    break;

                case Mode.Custom:
                    if (_selectCardCoroutine != null)
                    {
                        foreach (CardSource cardSource in _targetCards)
                        {
                            yield return StartCoroutine(_selectCardCoroutine(cardSource));
                        }
                    }
                    break;
            }

            if (handCards.Count >= 1)
            {
                yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddHandCards(handCards, false, _cardEffect));
            }

            #region ログ追加

            if (!_notAddLog)
            {
                if (_isShowOpponent || _selectPlayer.isYou)
                {
                    if (_targetCards.Count >= 1)
                    {
                        log += "\n";

                        PlayLog.OnAddLog?.Invoke(log);
                    }
                }
            }

            #endregion
        }

        if (_afterSelectCardCoroutine != null)
        {
            yield return StartCoroutine(_afterSelectCardCoroutine(_targetCards));
        }

        if (_afterSelectIndexCoroutine != null)
        {
            yield return StartCoroutine(_afterSelectIndexCoroutine(_slectedInexesInList));
        }

        GManager.instance.turnStateMachine.gameContext.IsSecurityLooking = false;

        GManager.instance.turnStateMachine.IsSelecting = oldIsSelecting;

        _activationDepth--;

        if (_suspendedSelections.Count > 0)
        {
            _suspendedSelections.Pop().Restore(this);
        }
    }

    [PunRPC]
    public void SetTargetCardAndIndicies(int playerID, int[] CardIDs, int[] Indicies)
    {
        Player player = GManager.instance.GetPlayerFromID(playerID);

        if (!player)
        {
            return;
        }

        player.QueuePlayerSelection(new CardSelection(CardIDs));
        player.QueuePlayerSelection(new CardSelection(Indicies));
    }
}