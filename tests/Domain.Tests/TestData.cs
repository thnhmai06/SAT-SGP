namespace SGP.Domain;

internal static class TestData
{
    public static Player[] Players(int count)
    {
        return [.. Enumerable.Range(0, count).Select(_ => new Player())];
    }

    public static Group Group(params Player[] players)
    {
        return new Group(players);
    }

    public static Round Round(params Player[][] groups)
    {
        return new Round(groups.Select(players => new Group(players)));
    }
}