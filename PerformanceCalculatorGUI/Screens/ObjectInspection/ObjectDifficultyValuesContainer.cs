// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Audio.Track;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osu.Game.Rulesets.Catch.Difficulty.Evaluators;
using osu.Game.Rulesets.Catch.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Difficulty.Data;
using osu.Game.Rulesets.Osu.Difficulty.Utils;
using osu.Game.Rulesets.Taiko.Difficulty.Evaluators;
using osu.Game.Rulesets.Taiko.Difficulty.Preprocessing;
using osu.Game.Rulesets.Taiko.Objects;
using osuTK;

namespace PerformanceCalculatorGUI.Screens.ObjectInspection
{
    public partial class ObjectDifficultyValuesContainer : Container
    {
        [Resolved]
        private Bindable<IReadOnlyList<Mod>> appliedMods { get; set; } = null!;

        [Resolved]
        private Track track { get; set; } = null!;

        private SpriteText hitObjectTypeText = null!;

        private FillFlowContainer flowContainer = null!;

        public Bindable<DifficultyHitObject?> CurrentDifficultyHitObject { get; } = new Bindable<DifficultyHitObject?>();

        // the osu ruleset does not use DifficultyHitObjects, so the diagnostic information and an index bindable is used instead.
        public OsuDifficultyDiagnostics? OsuDifficultyDiagnostics;
        public Bindable<int> CurrentOsuDifficultyDataIndex = new Bindable<int>(-1);

        private const int hit_object_type_container_height = 50;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colors)
        {
            Children = new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = colors.Background5
                },
                new OsuScrollContainer
                {
                    Padding = new MarginPadding(10) { Top = hit_object_type_container_height + 10 },
                    RelativeSizeAxes = Axes.Both,
                    ScrollbarAnchor = Anchor.TopLeft,
                    Child = flowContainer = new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(10)
                    },
                },
                new Container
                {
                    Name = "Hit object type name container",
                    RelativeSizeAxes = Axes.X,
                    Height = hit_object_type_container_height,
                    Margin = new MarginPadding { Bottom = 10 },
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            Colour = colors.Background6,
                            RelativeSizeAxes = Axes.Both
                        },
                        hitObjectTypeText = new OsuSpriteText
                        {
                            Font = new FontUsage(size: 30),
                            Padding = new MarginPadding(10)
                        }
                    }
                }
            };

            CurrentDifficultyHitObject.ValueChanged += h => updateValues(h.NewValue);
            CurrentOsuDifficultyDataIndex.ValueChanged += h => drawOsuValues(h.NewValue);
        }

        private void updateValues(DifficultyHitObject? hitObject)
        {
            flowContainer.Clear();

            if (hitObject == null)
            {
                hitObjectTypeText.Text = "";
                return;
            }

            hitObjectTypeText.Text = hitObject.BaseObject.GetType().Name;

            switch (hitObject)
            {
                case TaikoDifficultyHitObject taikoDifficultyHitObject:
                {
                    drawTaikoValues(taikoDifficultyHitObject);
                    break;
                }

                case CatchDifficultyHitObject catchDifficultyHitObject:
                {
                    drawCatchValues(catchDifficultyHitObject);
                    break;
                }
            }
        }

        private void drawOsuValues(int curr)
        {
            flowContainer.Clear();
            hitObjectTypeText.Text = "";
            if (curr == -1)
                return;

            OsuDifficultyData difficultyData = OsuDifficultyData.MapBufferToStruct(OsuDifficultyDiagnostics!.DifficultyData!);
            OsuSkillData skillData = OsuSkillData.MapBufferToStruct(OsuDifficultyDiagnostics.SkillData!);
            hitObjectTypeText.Text = $"{Enum.GetName((ODHO)((int)difficultyData.Flags[curr] & 0b_00000000_01111111))}";

            // get the aim deltatime since it isn't stored anywhere.
            float aimDeltaTime = curr > 0 ? (float)(difficultyData.Time[curr] - difficultyData.Time[curr - 1]) : 0;

            // get the speed deltatime since it isn't stored anywhere.
            float speedDeltaTime = 0;
            if ((difficultyData.Flags[curr] & ODHO.ActivelyClicked) == ODHO.ActivelyClicked)
                for (int prev = curr - 1; prev >= 0; prev--)
                    if ((difficultyData.Flags[prev] & ODHO.ActivelyClicked) == ODHO.ActivelyClicked)
                    {
                        speedDeltaTime = (float)(difficultyData.Time[curr] - difficultyData.Time[prev]);
                        break;
                    }


            flowContainer.AddRange(new[]
            {
                new ObjectInspectorDifficultyValue("Index", curr),
                new ObjectInspectorDifficultyValue("Time", difficultyData.Time[curr]),
                new ObjectInspectorDifficultyValue("Position", new Vector2(difficultyData.X[curr], difficultyData.Y[curr])),
                new ObjectInspectorDifficultyValue("AimDeltaTime", aimDeltaTime),
                new ObjectInspectorDifficultyValue("SpeedDeltaTime", speedDeltaTime),
                new ObjectInspectorDifficultyValue("RhythmCase", OsuDifficultyDiagnostics.RhythmCase![curr]),
                new ObjectInspectorDifficultyValue("RhythmDifficulty", skillData.RhythmDifficulty![curr]),
                new ObjectInspectorDifficultyValue("ReadingHistoricalDist", OsuDifficultyDiagnostics.ReadingMinHistoricalDistance![curr]),
                new ObjectInspectorDifficultyValue("ReadingRecentDist", OsuDifficultyDiagnostics.ReadingMinRecentDistance![curr]),
                new ObjectInspectorDifficultyValue("ReadingDifficulty", skillData.ReadingDifficulty[curr]),
                new ObjectInspectorDifficultyValue("ReadingStrain", skillData.ReadingStrain[curr]),
                new ObjectInspectorDifficultyValue("ReadingEqualityChange", OsuDifficultyDiagnostics.ReadingTimeDistanceEqualityChange![curr]),
            });
        }

        private void drawTaikoValues(TaikoDifficultyHitObject hitObject)
        {
            flowContainer.AddRange(new[]
            {
                new ObjectInspectorDifficultyValue("Delta Time", hitObject.DeltaTime),
                new ObjectInspectorDifficultyValue("Effective BPM", hitObject.EffectiveBPM),
                new ObjectInspectorDifficultyValue("Rhythm Ratio", hitObject.RhythmData.Ratio),
                new ObjectInspectorDifficultyValue("Colour Difficulty", ColourEvaluator.EvaluateDifficultyOf(hitObject)),
                new ObjectInspectorDifficultyValue("Stamina Difficulty", StaminaEvaluator.EvaluateDifficultyOf(hitObject)),
                new ObjectInspectorDifficultyValue("Rhythm Difficulty", osu.Game.Rulesets.Taiko.Difficulty.Evaluators.RhythmEvaluator.EvaluateDifficultyOf(hitObject)),
            });

            if (hitObject.BaseObject is Hit hit)
            {
                flowContainer.AddRange(new[]
                {
                    new ObjectInspectorDifficultyValue($"Mono ({hit.Type}) Index", hitObject.MonoIndex),
                    new ObjectInspectorDifficultyValue("Note Index", hitObject.NoteIndex),
                });
            }
        }

        private void drawCatchValues(CatchDifficultyHitObject hitObject)
        {
            flowContainer.AddRange(new[]
            {
                new ObjectInspectorDifficultyValue("Strain Time", hitObject.StrainTime),
                new ObjectInspectorDifficultyValue("Normalized Position", hitObject.NormalizedPosition),
                new ObjectInspectorDifficultyValue("Last Normalized Position", hitObject.LastNormalizedPosition),
                new ObjectInspectorDifficultyValue("Player Position", hitObject.PlayerPosition),
                new ObjectInspectorDifficultyValue("Last Player Position", hitObject.LastPlayerPosition),
                new ObjectInspectorDifficultyValue("Distance Moved", hitObject.DistanceMoved),
                new ObjectInspectorDifficultyValue("Exact Distance Moved", hitObject.ExactDistanceMoved),
                new ObjectInspectorDifficultyValue("Movement Difficulty", MovementEvaluator.EvaluateDifficultyOf(hitObject)),
            });
        }
    }
}
