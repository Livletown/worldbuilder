// HistoricalModelCardFit.cs (subset 3.3 Interface)
//
// WHAT: another part of the HistoricalModelCard class ("partial class"): the lines
// where the user says how a model fits: what each of its offices becomes, and which
// trait of the country answers each thing it needs. The first answers come from
// subset 1.25 (ModelOffices.cs, ModelFit.cs), so usually nothing has to be touched.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.HistoricalElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>How a model fits a country (see the file header).</summary>
internal sealed partial class HistoricalModelCard
{
    private const int MostValuesNamed = 4;

    private readonly Control fitTitle = InfoButton.Beside(new TextBlock { Text = "How it fits", Classes = { "heading" } },
        "What the model needs from the people, and what answers it. Your own traits and the substates of your map come first; what your country does not have is added to it, with rough shares. When a trait says who can vote, yours is taken only if its values have the same names.\n\n"
        + "\"Do without\" drops the condition: without an estate, for example, everybody of age votes.");

    private readonly StackPanel fitRows = new StackPanel { Spacing = 4 };
    private readonly Dictionary<TraitRole, TraitFit> picked = new Dictionary<TraitRole, TraitFit>();  // by the user, in the lists
    private readonly Dictionary<TraitRole, TraitFit> chosen = new Dictionary<TraitRole, TraitFit>();
    private List<ModelNeed> needs = new List<ModelNeed>();

    // An office of the model: its tick, what it becomes, and its law in words.
    private sealed record OfficeRow(ModelOffice Office, List<OfficeTarget> Targets, CheckBox Tick, ComboBox Becomes, TextBlock Law, Control Panel)
    {
        public bool IsTaken
        {
            get { return Tick.IsChecked == true; }
        }

        public OfficeTarget Target
        {
            get { return Targets[Math.Max(0, Becomes.SelectedIndex)]; }
        }
    }

    private List<(ModelOffice Office, OfficeTarget Target)> Taken()
    {
        return rows.FindAll(row => row.IsTaken).ConvertAll(row => (row.Office, row.Target));
    }

    private Dictionary<TraitRole, TraitFit> Fits()
    {
        Dictionary<TraitRole, TraitFit> fits = new Dictionary<TraitRole, TraitFit>();
        needs.ForEach(need => fits[need.Trait.Role] = chosen[need.Trait.Role]);
        return fits;
    }

    private void MakeRows(ModelEntry entry)
    {
        rows.Clear();
        chosen.Clear();
        picked.Clear();
        List<ModelOffice> ticked = new List<ModelOffice>(entry.Offices);
        Dictionary<ModelOffice, int> firsts = FirstChoices(entry.Model, ticked);
        foreach (ModelOffice office in entry.Model.Offices)
        {
            List<OfficeTarget> targets = ModelOffices.Targets(office, country!, desk.Editor.Characters);
            int first = firsts[office];
            CheckBox tick = new CheckBox { Name = "ModelOffice:" + office.Name, Content = office.Name, IsChecked = ticked.Contains(office), MinWidth = 180 };
            ComboBox becomes = new ComboBox { Name = "Becomes:" + office.Name, ItemsSource = targets.ConvertAll(TargetWords), SelectedIndex = first, MinHeight = 28, MaxWidth = 380 };
            TextBlock law = Small("");
            law.Margin = new Thickness(28, 0, 0, 4);
            WrapPanel line = new WrapPanel { ItemSpacing = 8 };
            line.Children.Add(tick);
            if (country!.StateId != null || targets.Count > 1)
            {
                line.Children.Add(becomes);
            }

            StackPanel panel = new StackPanel();
            panel.Children.Add(line);
            panel.Children.Add(law);
            OfficeRow row = new OfficeRow(office, targets, tick, becomes, law, panel);
            tick.IsCheckedChanged += (sender, e) => RefreshChoices();
            becomes.SelectionChanged += (sender, e) => TakeTarget(row);
            rows.Add(row);
        }
    }

    // What each office becomes at first. Those that are ticked choose before the others among the offices of the state.
    private Dictionary<ModelOffice, int> FirstChoices(HistoricalModel model, List<ModelOffice> ticked)
    {
        List<ModelOffice> order = new List<ModelOffice>(ticked);
        order.AddRange(new List<ModelOffice>(model.Offices).FindAll(office => !ticked.Contains(office)));
        Dictionary<ModelOffice, int> firsts = new Dictionary<ModelOffice, int>();
        List<string> taken = new List<string>();
        foreach (ModelOffice office in order)
        {
            List<OfficeTarget> targets = ModelOffices.Targets(office, country!, desk.Editor.Characters);
            firsts[office] = ModelOffices.FirstChoice(office, targets, desk.Editor.Characters, taken);
            taken.Add(targets[firsts[office]].OfficeId ?? "");
        }

        return firsts;
    }

    // Two offices of the model cannot become the same one: the other gives it up.
    private void TakeTarget(OfficeRow row)
    {
        foreach (OfficeRow other in rows)
        {
            bool isSame = other != row && !row.Target.IsNew && other.Target.OfficeId == row.Target.OfficeId && other.Target.ElectionId == row.Target.ElectionId;
            if (isSame)
            {
                other.Becomes.SelectedIndex = other.Targets.FindIndex(target => target.IsNew);
            }
        }

        RefreshWords();
    }

    private string TargetWords(OfficeTarget target)
    {
        if (target.IsNew)
        {
            return country!.StateId == null ? "a new election" : "a new office";
        }

        string seats = target.Seats == 0 ? "" : target.Seats == 1 ? ", 1 seat" : ", " + target.Seats + " seats";
        return target.Name + seats + (target.ElectionId != null ? " (its law changes)" : " (your office)");
    }

    // One line for each need, with the answers in a list; what the user picked stays while it is possible.
    private void RefreshFits()
    {
        needs = Model == null || country == null ? new List<ModelNeed>() : ModelFit.Needs(Model, Taken().ConvertAll(one => one.Office), WithParties);
        fitRows.Children.Clear();
        foreach (ModelNeed need in needs)
        {
            List<TraitFit> answers = ModelFit.Answers(need, country!, desk.Editor.Attributes, IsNewCountry);
            TraitRole role = need.Trait.Role;
            // Found by its name: a country that is not on the map yet gets new IDs each time it is worked out.
            int index = picked.TryGetValue(role, out TraitFit? before) ? answers.FindIndex(one => one.Kind == before.Kind && one.Name == before.Name) : -1;
            index = Math.Max(0, index);
            chosen[role] = answers[index];
            ComboBox box = new ComboBox { Name = "Fit:" + role, ItemsSource = answers.ConvertAll(answer => AnswerWords(need, answer)), SelectedIndex = index, MinHeight = 28, MaxWidth = 560 };
            box.SelectionChanged += (sender, e) =>
            {
                if (box.SelectedIndex >= 0)
                {
                    chosen[role] = answers[box.SelectedIndex];
                    picked[role] = answers[box.SelectedIndex];
                    RefreshWords();
                }
            };
            Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("180,*") };
            line.Children.Add(new TextBlock { Text = NeedWords(need), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            Grid.SetColumn(box, 1);
            box.HorizontalAlignment = HorizontalAlignment.Left;
            line.Children.Add(box);
            fitRows.Children.Add(line);
        }

        // A country made from nothing takes everything from the model: there is nothing to choose.
        bool hasChoice = country?.Traits.Count > 0 && needs.Count > 0;
        fitTitle.IsVisible = hasChoice;
        fitRows.IsVisible = hasChoice;
    }

    private static string NeedWords(ModelNeed need)
    {
        string name = need.Trait.Role == TraitRole.Age ? "Age" : need.Trait.Name;
        return name + (need.ForSeats && need.ForVoters ? " (seats, voters)" : need.ForSeats ? " (seats)" : need.ForVoters ? " (voters)" : " (likings)");
    }

    private static string AnswerWords(ModelNeed need, TraitFit answer)
    {
        return answer.Kind switch
        {
            FitKind.Own => "your trait " + answer.Name,
            FitKind.FromMap => answer.Name + ", from the map",
            FitKind.Added => "add " + answer.Name + ": " + ValueWords(need.Trait),
            _ => "do without",
        };
    }

    private static string ValueWords(ModelTrait trait)
    {
        List<string> names = new List<ModelValue>(trait.Values).ConvertAll(value => value.Name);
        int others = names.Count - MostValuesNamed;
        return others <= 1 ? string.Join(", ", names) : string.Join(", ", names.GetRange(0, MostValuesNamed)) + " and " + others + " others";
    }
}
