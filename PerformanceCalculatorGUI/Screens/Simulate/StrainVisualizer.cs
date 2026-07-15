// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Difficulty.Skills;
using osu.Game.Rulesets.Osu.Difficulty.Data;
using osu.Game.Rulesets.Osu.Difficulty.Utils;
using osu.Game.Screens.Edit.Compose.Components.Timeline;
using osuTK.Graphics;
using Vector2 = osuTK.Vector2;
using PerformanceCalculatorGUI.Components;
using PerformanceCalculatorGUI.Components.TextBoxes;
using Microsoft.Toolkit.HighPerformance.Buffers;
using System.Numerics.Tensors;

namespace PerformanceCalculatorGUI.Screens.Simulate
{
    public partial class StrainVisualizer : Container
    {
        private readonly List<Bindable<bool>> graphToggles = new List<Bindable<bool>>();

        public readonly Bindable<int> TimeUntilFirstStrain = new Bindable<int>();

        private ZoomableScrollContainer graphsContainer = null!;
        private FillFlowContainer legendContainer = null!;

        private ColourInfo[] skillColours = [];

        [Resolved]
        private OverlayColourProvider? colourProvider { get; set; }

        [Resolved]
        private Bindable<DifficultyCalculator?> difficultyCalculator { get; set; } = null!;

        private const int strain_length = 400;

        public StrainVisualizer()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        private float graphAlpha;

        private void updateGraphs(ValueChangedEvent<DifficultyCalculator?> val)
        {
            graphsContainer.Clear();

            if (val.NewValue is not IExtendedDifficultyCalculator extendedDifficultyCalculator)
                return;

            if (val.OldValue is null)
                return;

            if (val.NewValue is ExtendedOsuDifficultyCalculator)
            {
                return;
            }

            var skills = extendedDifficultyCalculator.GetSkills();

            if (skills.Length == 0)
            {
                legendContainer.Clear();
                graphToggles.Clear();
                return;
            }

            graphAlpha = Math.Min(1.5f / skills.Length, 0.9f);
            var strainLists = getStrainLists(skills);
            addStrainBars(skills, strainLists);
            addTooltipBars(strainLists);

            var oldSkills = (val.OldValue as IExtendedDifficultyCalculator)?.GetSkills();

            if (oldSkills == null || oldSkills.Length == 0 || !skills.All(x => oldSkills.Any(y => y.GetType().Name == x.GetType().Name)))
            {
                // skill list changed - recreate toggles
                legendContainer.Clear();
                graphToggles.Clear();

                for (int i = 0; i < skills.Length; i++)
                {
                    // this is ugly, but it works
                    var graphToggleBindable = new Bindable<bool>();
                    int graphNum = i;
                    graphToggleBindable.BindValueChanged(state =>
                    {
                        if (state.NewValue)
                        {
                            graphsContainer[graphNum].FadeTo(graphAlpha);
                        }
                        else
                        {
                            graphsContainer[graphNum].Hide();
                        }
                    });
                    graphToggles.Add(graphToggleBindable);

                    legendContainer.Add(new Container
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Masking = true,
                        CornerRadius = 10,
                        AutoSizeAxes = Axes.Both,
                        Children = new Drawable[]
                        {
                            new Box
                            {
                                RelativeSizeAxes = Axes.Both,
                                Colour = colourProvider?.Background4 ?? Color4.Gray
                            },
                            new ExtendedOsuCheckbox
                            {
                                Padding = new MarginPadding(10),
                                RelativeSizeAxes = Axes.None,
                                Width = 200,
                                Current = { BindTarget = graphToggleBindable, Default = true, Value = true },
                                LabelText = skills[i].GetType().Name,
                                TextColour = skillColours[i % skillColours.Length]
                            }
                        }
                    });
                }
            }
            else
            {
                for (int i = 0; i < skills.Length; i++)
                {
                    // graphs are visible by default, we want to hide ones that were disabled before
                    if (!graphToggles[i].Value)
                        graphsContainer[i].Hide();
                }
            }
        }

        [BackgroundDependencyLoader]
        private void load(OsuColour colours)
        {
            skillColours = new ColourInfo[]
            {
                colours.Blue,
                colours.Green,
                colours.Red,
                colours.Yellow,
                colours.Pink,
                colours.Cyan
            };

            Add(new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Masking = true,
                CornerRadius = ExtendedLabelledTextBox.CORNER_RADIUS,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = colourProvider?.Background5 ?? Color4.Gray,
                        Alpha = 0.6f
                    },
                    new FillFlowContainer
                    {
                        Padding = new MarginPadding(10),
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(5),
                        Children = new Drawable[]
                        {
                            graphsContainer = new ZoomableScrollContainer(1, 100, 1)
                            {
                                Height = 150,
                                RelativeSizeAxes = Axes.X
                            },
                            legendContainer = new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Full,
                                Spacing = new Vector2(5)
                            }
                        }
                    }
                }
            });

            difficultyCalculator.BindValueChanged(updateGraphs);
        }

        #region OsuGraphs
        public void UpdateOsuGraphs()
        {
            graphsContainer.Clear();

            if (difficultyCalculator.Value is not ExtendedOsuDifficultyCalculator extendedOsuDifficultyCalculator)
                return;

            OsuDifficultyDiagnostics diagnostics = extendedOsuDifficultyCalculator.Diagnostics;
            diagnostics.Timers.UpdateGraphs.Start();

            // abort updating the graphs if the all the diagnostic data is null, it likely means the graphs were disabled in release build testing
            if (diagnostics.DifficultyData == null && diagnostics.DifficultyDataExtension == null && diagnostics.SkillData == null && diagnostics.SkillDataExtension == null)
                return;

            // note that these do not take disposal ownership
            OsuDifficultyData difficultyData = OsuDifficultyData.MapBufferToStruct(diagnostics.DifficultyData!);
            OsuDifficultyDataExtension difficultyDataExtension = OsuDifficultyDataExtension.MapBufferToStruct(diagnostics.DifficultyDataExtension!);
            OsuSkillData skillData = OsuSkillData.MapBufferToStruct(diagnostics.SkillData!);
            OsuSkillDataExtension skillDataExtension = OsuSkillDataExtension.MapBufferToStruct(diagnostics.SkillDataExtension!);

            int dataLength = difficultyData.BeatmapInfo.Length;
            if (dataLength < 2) return;

            // get the duration of each bar
            using var buffer1 = SpanOwner<float>.Allocate(skillData.Time.Length);
            var barDurations = buffer1.Span;
            for (int i = 0; i < skillData.Time.Length - 1; i++)
                barDurations[i] = (float)(skillData.Time[i + 1] - skillData.Time[i]);

            // the final bar cannot be displayed because it has no endtime, so generate a mock duration using the final two objects
            barDurations[^1] = (float)(skillData.Time[^1] - skillData.Time[^2]);
            float totalTime = (float)(skillData.Time[^1] - skillData.Time[0] + barDurations[^1]); // the final mock duration is also added to the totalTime

            // get the widths of each bar
            using var buffer2 = SpanOwner<float>.Allocate(skillData.Time.Length);
            var barWidths = buffer2.Span;
            for (int i = 0; i < barWidths.Length; i++)
                barWidths[i] = (float)(barDurations[i] / totalTime);

            int highestRhythmIndex = 0;
            float highestDebugRhythmValue = float.MinValue;
            for (int i = 0; i < skillData.RhythmStrain.Length; i++)
                if (skillData.RhythmStrain[i] > highestDebugRhythmValue)
                    (highestRhythmIndex, highestDebugRhythmValue) = (i, skillData.RhythmStrain[i]);

            // create the tooltips
            using var tooltipBarBufferOwner = SpanOwner<string>.Allocate(dataLength);
            Span<string> tooltips = tooltipBarBufferOwner.Span;
            for (int i = 0; i < tooltips.Length; i++) // nuint i?
            {
                ODHO flags = difficultyData.Flags[i];

                tooltips[i] = new string(  // (the mask is clearing the bits which are not the true object type, to display only the object type.)
                $"Index: {i}             | {Enum.GetName((ODHO)((int)flags & 0b_00000000_01111111))}\n" +
                $"BeatmapIndex: {difficultyData.BeatmapIndex[i]} | secondaryCount: {difficultyData.SecondaryCount[i]} | isPrimary {((flags & ODHO.PrimaryObject) > 0 ? 1 : 0)}\n" +
                $"Editor: {TimeSpan.FromMilliseconds(difficultyData.Time[i]):mm\\:ss\\.fff} | Time: {difficultyData.Time[i]:f0}\n" +// todo format the way the editor formats it, i assume its simply through TimeSpan
                $"Duration: {barDurations[i]:f3}\n" +
                $"Followpoint: {(flags & ODHO.FollowPoint) == ODHO.FollowPoint} | NewCombo: {(flags & ODHO.NewCombo) == ODHO.NewCombo}\n" +
                $"Total Strain: {skillData.TotalStrain[i]:f3}\n" +
                $"Aim:        S:{skillData.AimStrain[i]:f3} D:{skillData.AimDifficulty[i]:f3}\n" +
                $"Speed:    S:{skillData.SpeedStrain[i]:f3} D:{skillData.SpeedDifficulty[i]:f3}\n" +
                $"Rhythm:  S:{skillData.RhythmStrain[i]:f3} D:{skillData.RhythmDifficulty[i]:f3}\n" +
                $"Reading: S:{skillData.ReadingStrain[i]:f3} D:{skillData.ReadingDifficulty[i]:f3}\n" +
                $"FL:           S:{skillData.FlashlightStrain[i]:f3} D:{skillData.FlashlightDifficulty[i]:f3}\n" +
                $"                                                                                            "); // lock the size to prevent dynamic resizing (the font isn't monospaced)
            }
            // create some buffers to hold the heights for the strain bars
            using var barHeightBufferOwner = SpanOwner<float>.Allocate(dataLength * 5);
            Span<float> aimHeights = barHeightBufferOwner.Span.Slice(0, dataLength);
            Span<float> speedHeights = barHeightBufferOwner.Span.Slice(dataLength, dataLength);
            Span<float> rhythmHeights = barHeightBufferOwner.Span.Slice(dataLength + dataLength, dataLength);
            Span<float> readingHeights = barHeightBufferOwner.Span.Slice(dataLength + dataLength + dataLength, dataLength);
            Span<float> flashlightHeights = barHeightBufferOwner.Span.Slice(dataLength + dataLength + dataLength + dataLength, dataLength);

            // calculate the bar heights, rather than overlap and rely on opacity, the bars overlap and peek above the previous bar.
            float strainMaxValueReciprocal = 1 / diagnostics.Misc.PerfectStrainMaxValue;
            aimHeights.Fill(float.Epsilon); // use almost zero instead of 0, because 0 becomes fully filled for some reason
            TensorPrimitives.MultiplyAdd(skillData.AimStrain, strainMaxValueReciprocal, aimHeights, aimHeights);
            TensorPrimitives.MultiplyAdd(skillData.SpeedStrain, strainMaxValueReciprocal, aimHeights, speedHeights);
            TensorPrimitives.MultiplyAdd(skillData.RhythmStrain, strainMaxValueReciprocal, speedHeights, rhythmHeights);
            TensorPrimitives.MultiplyAdd(skillData.ReadingStrain, strainMaxValueReciprocal, rhythmHeights, readingHeights);
            TensorPrimitives.MultiplyAdd(skillData.FlashlightStrain, strainMaxValueReciprocal, readingHeights, flashlightHeights);

            // create arrays for the bars
            OsuStrainBar[] aimBars = new OsuStrainBar[dataLength];
            OsuStrainBar[] speedBars = new OsuStrainBar[dataLength];
            OsuStrainBar[] rhythmBars = new OsuStrainBar[dataLength];
            OsuStrainBar[] readingBars = new OsuStrainBar[dataLength];
            OsuStrainBar[] flashlightBars = new OsuStrainBar[dataLength];
            OsuStrainBarTooltip[] tooltipBars = new OsuStrainBarTooltip[dataLength];

            // create bars
            // TODO: would be nice to optimize this because it creates a very long stall. (40 miliseconds on an average length map)
            // but i think the stall is caused by the texture, osu specific strainbars were created to remove the background bar to remove a texture, i think it helped by like 30%.
            for (int i = 0; i < dataLength; i++)
            {
                aimBars[i] = new OsuStrainBar(barWidths[i], aimHeights[i]);
                speedBars[i] = new OsuStrainBar(barWidths[i], speedHeights[i]);
                rhythmBars[i] = new OsuStrainBar(barWidths[i], rhythmHeights[i]);
                readingBars[i] = new OsuStrainBar(barWidths[i], readingHeights[i]);
                flashlightBars[i] = new OsuStrainBar(barWidths[i], flashlightHeights[i]);
                tooltipBars[i] = new OsuStrainBarTooltip(barWidths[i], tooltips[i]);
            }
            // create containers and put bars in them in reversed order
            graphsContainer.Add(new BufferedContainer(cachedFrameBuffer: true) { Colour = skillColours[4], RelativeSizeAxes = Axes.Both, Child = new FillFlowContainer<OsuStrainBar>() { Children = flashlightBars, RelativeSizeAxes = Axes.Both } });
            graphsContainer.Add(new BufferedContainer(cachedFrameBuffer: true) { Colour = skillColours[3], RelativeSizeAxes = Axes.Both, Child = new FillFlowContainer<OsuStrainBar>() { Children = readingBars, RelativeSizeAxes = Axes.Both } });
            graphsContainer.Add(new BufferedContainer(cachedFrameBuffer: true) { Colour = skillColours[2], RelativeSizeAxes = Axes.Both, Child = new FillFlowContainer<OsuStrainBar>() { Children = rhythmBars, RelativeSizeAxes = Axes.Both } });
            graphsContainer.Add(new BufferedContainer(cachedFrameBuffer: true) { Colour = skillColours[1], RelativeSizeAxes = Axes.Both, Child = new FillFlowContainer<OsuStrainBar>() { Children = speedBars, RelativeSizeAxes = Axes.Both } });
            graphsContainer.Add(new BufferedContainer(cachedFrameBuffer: true) { Colour = skillColours[0], RelativeSizeAxes = Axes.Both, Child = new FillFlowContainer<OsuStrainBar>() { Children = aimBars, RelativeSizeAxes = Axes.Both, } });
            graphsContainer.Add(new BufferedContainer(cachedFrameBuffer: true) { Colour = new Colour4(0, 0, 0, 0), RelativeSizeAxes = Axes.Both, Child = new FillFlowContainer<OsuStrainBarTooltip>() { Children = tooltipBars, RelativeSizeAxes = Axes.Both } });

            diagnostics.Timers.UpdateGraphs.Pause();
        }

        public partial class OsuStrainBar : Box
        {
            public OsuStrainBar(float width, float height)
            {
                Width = width;
                Height = height;
                RelativeSizeAxes = Axes.Both;
                Anchor = Anchor.BottomLeft;
                Origin = Anchor.BottomLeft;
            }
        }
        public partial class OsuStrainBarTooltip(float width, string tooltip) : OsuStrainBar(width, 1f), IHasTooltip
        {
            public LocalisableString TooltipText { get; } = tooltip;
        }
        #endregion

        private void addStrainBars(Skill[] skills, List<Strain[]> strainLists)
        {
            double strainMaxValue = strainLists.SelectMany(x => x).MaxBy(x => x.Difficulty)!.Difficulty;

            for (int i = 0; i < skills.Length; i++)
            {
                var strainGraph = new StrainBarGraph
                {
                    RelativeSizeAxes = Axes.Both,
                    MaxValue = (float)strainMaxValue
                };
                strainGraph.CreateBars(strainLists[i]);

                graphsContainer.AddRange(new Drawable[]
                {
                    new BufferedContainer(cachedFrameBuffer: true)
                    {
                        RelativeSizeAxes = Axes.Both,
                        Alpha = graphAlpha,
                        Colour = skillColours[i % skillColours.Length],
                        Child = strainGraph
                    }
                });
            }

            graphsContainer.Add(new OsuSpriteText
            {
                Font = OsuFont.GetFont(size: 10),
                Text = $"{strainMaxValue:0.00}"
            });
        }

        private void addTooltipBars(List<Strain[]> strainLists, int nBars = 1000)
        {
            double lastStrainTime = strainLists.SelectMany(x => x).MaxBy(x => x.StartTime)!.StartTime;

            var tooltipList = new List<string>();

            for (int i = 0; i < nBars; i++)
            {
                var strainTime = TimeSpan.FromMilliseconds(TimeUntilFirstStrain.Value + lastStrainTime * i / nBars);
                string tooltipText = $"~{strainTime:mm\\:ss\\.ff}";
                tooltipList.Add(tooltipText);
            }

            graphsContainer.AddRange(new Drawable[]
            {
                new BufferedContainer(cachedFrameBuffer: true)
                {
                    RelativeSizeAxes = Axes.Both,
                    Alpha = 1,
                    Child = new TooltipBarGraph
                    {
                        RelativeSizeAxes = Axes.Both,
                        Values = tooltipList
                    }
                }
            });
        }

        private List<Strain[]> getStrainLists(Skill[] skills)
        {
            var strainLists = new List<Strain[]>();

            foreach (var skill in skills)
            {
                switch (skill)
                {
                    case StrainSkill strainSkill:
                        strainLists.Add(getStrainSkillStrainList(strainSkill));
                        break;

                    default:
                        strainLists.Add(getStrainList(skill));
                        break;
                }
            }

            return strainLists;
        }

        private Strain[] getStrainSkillStrainList(StrainSkill strainSkill)
        {
            double[] strains = strainSkill.GetCurrentStrainPeaks().ToArray();

            var skillStrainList = new List<Strain>();

            for (int i = 0; i < strains.Length; i++)
            {
                double strain = strains[i];
                skillStrainList.Add(new Strain
                {
                    Difficulty = strain,
                    StartTime = strain_length * i, // todo: use actual strain length
                    EndTime = (strain_length * i) + strain_length
                });
            }

            return skillStrainList.ToArray();
        }

        private Strain[] getStrainList(Skill skill)
        {
            var difficultyObjects = (difficultyCalculator.Value as IExtendedDifficultyCalculator)!.GetDifficultyHitObjects();

            var difficulties = skill.GetObjectDifficulties();

            var skillStrainList = new List<Strain>();

            for (int i = 0; i < difficulties.Count - 1; i++)
            {
                double strain = difficulties[i];
                var difficultyObject = difficultyObjects[i];
                var nextDifficultyObject = i < difficulties.Count - 1 ? difficultyObjects[i + 1] : null;

                double startTime = difficultyObject.StartTime;
                double endTime = difficultyObject.EndTime;

                if (nextDifficultyObject != null)
                {
                    // cap length to object_length + strain_length to make map breaks display 0 difficulty instead of the last-object-before-break difficulty
                    endTime = Math.Min(endTime + strain_length, nextDifficultyObject.StartTime);
                }

                skillStrainList.Add(new Strain
                {
                    Difficulty = strain,
                    StartTime = startTime,
                    EndTime = endTime
                });

                // add blank bars between objects to make the graph consistent timescale-wise
                if (nextDifficultyObject != null && nextDifficultyObject.StartTime - endTime > 0)
                {
                    skillStrainList.Add(new Strain
                    {
                        Difficulty = 0,
                        StartTime = endTime,
                        EndTime = nextDifficultyObject.StartTime
                    });
                }

                // add blank strain_length bar in the end to make the object difficulties graph consistent with strain-based graphs
                if (nextDifficultyObject == null)
                {
                    skillStrainList.Add(new Strain
                    {
                        Difficulty = 0,
                        StartTime = endTime,
                        EndTime = endTime + strain_length
                    });
                }
            }

            return skillStrainList.ToArray();
        }
    }

    public partial class StrainBarGraph : FillFlowContainer<Bar>
    {
        /// <summary>
        /// Manually sets the max value, if null <see cref="Enumerable.Max(IEnumerable{float})"/> is instead used
        /// </summary>
        public float? MaxValue { get; set; }

        public void CreateBars(Strain[] values)
        {
            Clear();

            double maxLength = MaxValue ?? values.MaxBy(x => x.Difficulty)!.Difficulty;
            double totalWidth = values.Sum(x => x.Length);

            foreach (Strain val in values)
            {
                double length = 0;
                if (maxLength != 0)
                    length = val.Difficulty / maxLength;

                float size = (float)(val.Length / totalWidth);

                Add(new Bar
                {
                    RelativeSizeAxes = Axes.Both,
                    Size = new Vector2(size, 1),
                    Length = (float)length,
                    Direction = BarDirection.BottomToTop
                });
            }
        }
    }

    public partial class TooltipBar : Bar, IHasTooltip
    {
        public TooltipBar(string tooltip)
        {
            TooltipText = tooltip;
        }

        public LocalisableString TooltipText { get; }
    }

    public partial class TooltipBarGraph : FillFlowContainer<TooltipBar>
    {
        /// <summary>
        /// A list of strings that defines tooltips, don't make it too big
        /// </summary>
        public IEnumerable<string> Values
        {
            set
            {
                Clear();

                foreach (string tooltip in value)
                {
                    float size = value.Count();
                    if (size != 0)
                        size = 1.0f / size;

                    Add(new TooltipBar(tooltip)
                    {
                        RelativeSizeAxes = Axes.Both,
                        Size = new Vector2(size, 1),
                        Direction = BarDirection.BottomToTop
                    });
                }
            }
        }
    }

    public class Strain
    {
        public double Difficulty { get; set; }
        public double StartTime { get; set; }
        public double EndTime { get; set; }
        public double Length => EndTime - StartTime;
    }
}
