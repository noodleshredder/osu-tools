// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.


using System;
using System.Collections.Generic;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Skills;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Rulesets.Osu.Difficulty.Utils;

namespace PerformanceCalculatorGUI
{
    public class ExtendedOsuDifficultyCalculator : OsuDifficultyCalculator, IExtendedDifficultyCalculator
    {
        public ExtendedOsuDifficultyCalculator(IRulesetInfo ruleset, IWorkingBeatmap beatmap, OsuDifficultyDiagnostics diagnostics)
            : base(ruleset, beatmap, diagnostics)
        {
            diagnostics.RunGarbageCollection();
        }

        public Skill[] GetSkills() => throw new NotImplementedException();
        public DifficultyHitObject[] GetDifficultyHitObjects() => throw new NotImplementedException();
        protected override IEnumerable<DifficultyHitObject> CreateDifficultyHitObjects(IBeatmap beatmap, Mod[] mods) => throw new NotImplementedException();
        protected override Skill[] CreateSkills(IBeatmap beatmap, Mod[] mods) => throw new NotImplementedException();
    }
}
