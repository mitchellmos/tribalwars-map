using TWAUMM.Conquers;
using Xunit;
using ConquerReader = TWAUMM.Conquers.Conquers;

namespace TWAUMM.Tests;

public sealed class ConquersTests
{
    [Fact]
    public void ReduceToNetChanges_KeepsSingleConquer()
    {
        var result = ConquerReader.ReduceToNetChanges([
            Record(villageId: 10, timestamp: 100, newOwnerId: 2, oldOwnerId: 1)
        ]);

        var conquer = Assert.Single(result);
        Assert.Equal((ulong)10, conquer.VillageId);
        Assert.Equal((ulong)2, conquer.NewOwnerId);
        Assert.Equal((ulong)1, conquer.OldOwnerId);
    }

    [Fact]
    public void ReduceToNetChanges_RemovesVillageReturnedToInitialOwner()
    {
        var result = ConquerReader.ReduceToNetChanges([
            Record(villageId: 10, timestamp: 100, newOwnerId: 2, oldOwnerId: 1),
            Record(villageId: 10, timestamp: 200, newOwnerId: 1, oldOwnerId: 2)
        ]);

        Assert.Empty(result);
    }

    [Fact]
    public void ReduceToNetChanges_CreditsLatestNewOwnerAndEarliestOldOwner()
    {
        var result = ConquerReader.ReduceToNetChanges([
            Record(villageId: 10, timestamp: 100, newOwnerId: 2, oldOwnerId: 1),
            Record(villageId: 10, timestamp: 200, newOwnerId: 1, oldOwnerId: 2),
            Record(villageId: 10, timestamp: 300, newOwnerId: 3, oldOwnerId: 1)
        ]);

        var conquer = Assert.Single(result);
        Assert.Equal((ulong)3, conquer.NewOwnerId);
        Assert.Equal((ulong)1, conquer.OldOwnerId);
    }

    [Fact]
    public void ReduceToNetChanges_UsesTimestampsWhenRecordsAreNotChronological()
    {
        var result = ConquerReader.ReduceToNetChanges([
            Record(villageId: 10, timestamp: 300, newOwnerId: 3, oldOwnerId: 1),
            Record(villageId: 10, timestamp: 100, newOwnerId: 2, oldOwnerId: 1),
            Record(villageId: 10, timestamp: 200, newOwnerId: 1, oldOwnerId: 2)
        ]);

        var conquer = Assert.Single(result);
        Assert.Equal((ulong)3, conquer.NewOwnerId);
        Assert.Equal((ulong)1, conquer.OldOwnerId);
    }

    [Fact]
    public void ReduceToNetChanges_ReducesVillagesIndependently()
    {
        var result = ConquerReader.ReduceToNetChanges([
            Record(villageId: 10, timestamp: 100, newOwnerId: 2, oldOwnerId: 1),
            Record(villageId: 20, timestamp: 110, newOwnerId: 5, oldOwnerId: 4),
            Record(villageId: 10, timestamp: 200, newOwnerId: 1, oldOwnerId: 2)
        ]);

        var conquer = Assert.Single(result);
        Assert.Equal((ulong)20, conquer.VillageId);
        Assert.Equal((ulong)5, conquer.NewOwnerId);
        Assert.Equal((ulong)4, conquer.OldOwnerId);
    }

    private static ConquerRecord Record(
        ulong villageId,
        long timestamp,
        ulong newOwnerId,
        ulong oldOwnerId)
    {
        return new ConquerRecord(villageId, timestamp, newOwnerId, oldOwnerId);
    }
}
