// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Drawables;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Rulesets.Osu.Difficulty.Data;
using osu.Game.Rulesets.Osu.Difficulty.Utils;
using osu.Game.Rulesets.Osu.Edit;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.UI;

namespace PerformanceCalculatorGUI.Screens.ObjectInspection
{
    public partial class OsuObjectInspectorRuleset : DrawableOsuEditorRuleset
    {
        public OsuDifficultyDiagnostics Diagnostics;

        [Resolved]
        private ObjectDifficultyValuesContainer objectDifficultyValuesContainer { get; set; } = null!;

        [Resolved]
        private Bindable<DifficultyCalculator?> difficultyCalculator { get; set; } = null!;

        public OsuObjectInspectorRuleset(Ruleset ruleset, IBeatmap beatmap, IReadOnlyList<Mod> mods)
            : base(ruleset, beatmap, mods)
        {
        }

        protected override void LoadComplete()
        {
            var extendedDifficultyCalculator = (IExtendedDifficultyCalculator?)difficultyCalculator.Value;

            if (extendedDifficultyCalculator != null)
            {
                Diagnostics = ((OsuDifficultyCalculator)difficultyCalculator.Value!).Diagnostics;
                objectDifficultyValuesContainer.OsuDifficultyDiagnostics = Diagnostics;
            }

            base.LoadComplete();
        }

        protected override void Update()
        {
            base.Update();

            OsuDifficultyData difficultyData = OsuDifficultyData.MapBufferToStruct(Diagnostics.DifficultyData!);

            int difficultyDataIndex = -1;
            for (int i = difficultyData.Time.Length - 1; i >= 0; i--)
                if (difficultyData.Time[i] <= Clock.CurrentTime)
                {
                    difficultyDataIndex = i;
                    break;
                }
            objectDifficultyValuesContainer.CurrentOsuDifficultyDataIndex.Value = difficultyDataIndex;
        }

        public override bool PropagatePositionalInputSubTree => false;

        public override bool PropagateNonPositionalInputSubTree => false;

        protected override Playfield CreatePlayfield() => new OsuObjectInspectorPlayfield();

        private partial class OsuObjectInspectorPlayfield : OsuPlayfield
        {
            protected override GameplayCursorContainer? CreateCursor() => null;

            protected override void OnNewDrawableHitObject(DrawableHitObject d)
            {
                base.OnNewDrawableHitObject(d);
                d.ApplyCustomUpdateState += updateState;
            }

            private void updateState(DrawableHitObject hitObject, ArmedState state)
            {
            }
        }
    }
}
