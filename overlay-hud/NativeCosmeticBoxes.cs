using System;

namespace OverlayHUD
{
    internal enum CosmeticPlacement { Hidden, UnderTimer, ByRarity }

    // One snapshot of RoundDirector's roster. Rarity indices follow SemiFunc.Rarity.
    internal struct NativeCosmeticBoxes
    {
        internal const int Rarities = 4;
        private int common, uncommon, rare, ultraRare;
        internal int Total { get; private set; }
        internal int Remaining => common + uncommon + rare + ultraRare;

        internal NativeCosmeticBoxes(int registered, int previousTotal) : this()
        {
            Total = Math.Max(registered, previousTotal);
        }

        internal int Count(int rarity)
        {
            switch (rarity)
            {
                case 0: return common;
                case 1: return uncommon;
                case 2: return rare;
                case 3: return ultraRare;
                default: return 0;
            }
        }

        internal void Add(int rarity)
        {
            if (rarity < 0 || rarity >= Rarities) return;
            switch (rarity)
            {
                case 0: common++; break;
                case 1: uncommon++; break;
                case 2: rare++; break;
                case 3: ultraRare++; break;
            }
        }

        internal CosmeticPlacement Placement(NativeHudOptions options)
        {
            if (!options.ShowCosmeticBoxes || Remaining == 0) return CosmeticPlacement.Hidden;
            return options.CosmeticBoxLayout == "ByRarity"
                ? CosmeticPlacement.ByRarity : CosmeticPlacement.UnderTimer;
        }
    }
}
