using System;

namespace RetroFPS.Run.Cards
{
    /// <summary>Up to three offered cards, compacted into zero-based slots.</summary>
    public readonly struct CardOffer
    {
        private readonly CurseBlessingDefinition _first;
        private readonly CurseBlessingDefinition _second;
        private readonly CurseBlessingDefinition _third;

        /// <summary>Creates an offer from its non-null entries.</summary>
        public CardOffer(CurseBlessingDefinition first, CurseBlessingDefinition second)
            : this(first, second, null) { }

        /// <summary>Preserves the relative order of non-null entries.</summary>
        public CardOffer(CurseBlessingDefinition first, CurseBlessingDefinition second, CurseBlessingDefinition third)
        {
            _first = first != null ? first : second;
            _second = first != null ? second : null;
            _third = null;
            if (_first == null) _first = third;
            else if (_second == null) _second = third;
            else _third = third;
        }

        /// <summary>Number of non-null cards in the offer.</summary>
        public int Count => _third != null ? 3 : _second != null ? 2 : _first != null ? 1 : 0;

        /// <summary>Returns the card at a zero-based offer index.</summary>
        public CurseBlessingDefinition Get(int index)
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            return index == 0 ? _first : index == 1 ? _second : _third;
        }

        /// <summary>Checks whether the exact non-null card belongs to this offer.</summary>
        public bool Contains(CurseBlessingDefinition card)
            => card != null && (ReferenceEquals(card, _first) || ReferenceEquals(card, _second)
                || ReferenceEquals(card, _third));
    }
}
