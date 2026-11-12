namespace SGP.Domain;

internal static class TestData
{
    public static Player[] Players(int count) => [.. Enumerable.Range(0, count).Select(_ => new Player())];

    public static Group Group(params Player[] players) => new(players);

    public static Round Round(params Player[][] groups) => new(groups.Select(players => new Group(players)));
}
