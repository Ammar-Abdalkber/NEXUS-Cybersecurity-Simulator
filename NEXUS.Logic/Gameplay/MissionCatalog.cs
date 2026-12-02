using NEXUS.Gameplay.Missions;

namespace NEXUS.Gameplay;

public static class MissionCatalog
{
    public const int Count = 3;

    public static Mission Create(int index) => index switch
    {
        1 => new Mission01(),
        2 => new Mission02(),
        3 => new Mission03(),
        _ => throw new ArgumentOutOfRangeException(nameof(index), $"Unknown mission {index}.")
    };

    public static IReadOnlyList<Mission> CreateAll()
    {
        var list = new List<Mission>(Count);
        for (int i = 1; i <= Count; i++) list.Add(Create(i));
        return list;
    }
}
