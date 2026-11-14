using SGP.Domain;
using XenoAtom.Terminal;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Geometry;
using XenoAtom.Terminal.UI.Styling;
using Group = XenoAtom.Terminal.UI.Controls.Group;

namespace SGP;

/// <summary>The interactive form that fills in the same options as the command line.</summary>
internal static class Form
{
    /// <summary>Shows the form and returns the command chosen, or <see langword="null" /> if the user quit.</summary>
    public static Command? Ask()
    {
        var mode = new State<int>(0);
        var groups = new State<int>(3);
        var size = new State<int>(3);
        var weeks = new State<int>(4);
        var outDir = new State<string?>("capacity-results");
        var timeout = new State<int>(Command.DefaultTimeoutSeconds);
        var parallel = new State<int>(1);
        var picked = Registry.Names.ToDictionary(n => n, _ => new State<bool>(true));
        Command? chosen = null;

        var solvers =
            new VStack([.. Registry.Names.Select(n => (Visual)new CheckBox(n).IsChecked(picked[n]))]).Spacing(0);
        var fields = new ComputedVisual(() => mode.Value == 0
            ? new VStack(Field("groups (g)", new NumberBox<int>().Value(groups)),
                Field("players per group (p)", new NumberBox<int>().Value(size)),
                Field("weeks (w)", new NumberBox<int>().Value(weeks))).Spacing(0)
            : new VStack(Field("output folder", new TextBox().Text(outDir).MinWidth(30)),
                Field("parallel runs", new NumberBox<int>().Value(parallel))).Spacing(0));
        var message = new State<string>("");

        var run = new Button("Run").Tone(ControlTone.Primary).Click(() =>
        {
            var names = Registry.Names.Where(n => picked[n].Value).ToList();

            if (names.Count == 0)
            {
                message.Value = "Pick at least one solver.";
                return;
            }

            try
            {
                if (parallel.Value < 1)
                    throw new ArgumentException("Parallel runs must be at least 1.");

                chosen = mode.Value == 0
                    ? new Command.Solve([new Instance(groups.Value, size.Value, weeks.Value)], names, timeout.Value)
                    : string.IsNullOrWhiteSpace(outDir.Value)
                        ? throw new ArgumentException("Give an output folder.")
                        : new Command.Capacity(outDir.Value, names, timeout.Value, parallel.Value);
                message.Value = "";
            }
            catch (ArgumentException e)
            {
                message.Value = e.Message;
            }
        });

        var root = new VStack(
            new TextBlock("SGP: Social Golfer Problem"),
            Field("command", new Select<string>().Items("solve", "capacity").SelectedIndex(mode)),
            fields,
            Field("timeout (s, 0 = unlimited)", new NumberBox<int>().Value(timeout)),
            new Group("solvers").Content(solvers),
            new TextBlock(() => message.Value),
            new HStack(run, new TextBlock("Ctrl+Q quits")).Spacing(2)).Spacing(1).Pad(new Thickness(1));

        Terminal.Run(root, () => chosen is null ? TerminalLoopResult.Continue : TerminalLoopResult.Stop);

        return chosen;
    }

    private static HStack Field(string label, Visual input)
    {
        return new HStack(new TextBlock(label).MinWidth(24), input);
    }
}