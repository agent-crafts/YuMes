using YuMes.Domain.Entities;
using Xunit;

namespace YuMes.Domain.Tests.Entities;

public sealed class DisciplineTests
{
    [Fact]
    public void Description_is_optional_trimmed_and_can_be_cleared()
    {
        var discipline = Discipline.Create("Engineering", "  Build software  ");
        Assert.Equal("Build software", discipline.Description);
        discipline.Update("Technology", " ");
        Assert.Equal("Technology", discipline.Name);
        Assert.Null(discipline.Description);
        Assert.NotNull(discipline.UpdatedAtUtc);
        Assert.Null(Discipline.Create("Engineering").Description);
    }

    [Fact]
    public void Invalid_description_does_not_mutate_discipline()
    {
        var discipline = Discipline.Create("Engineering", new string('a', Discipline.DescriptionLimit));
        Assert.Throws<ArgumentException>(() => discipline.Update("Technology", new string('a', Discipline.DescriptionLimit + 1)));
        Assert.Throws<ArgumentException>(() => Discipline.Create("Engineering", "bad\0text"));
        Assert.Equal("Engineering", discipline.Name);
        Assert.Equal(Discipline.DescriptionLimit, discipline.Description!.Length);
        discipline.SoftDelete();
        Assert.Throws<InvalidOperationException>(() => discipline.Update("Technology", null));
    }

    [Fact]
    public void SoftDelete_preserves_identity_and_prevents_rename()
    {
        var discipline = Discipline.Create("Engineering");
        var id = discipline.Id;
        Assert.True(discipline.IsActive);
        discipline.SoftDelete();
        Assert.False(discipline.IsActive);
        Assert.Equal(id, discipline.Id);
        Assert.Equal("Engineering", discipline.Name);
        Assert.NotNull(discipline.UpdatedAtUtc);
        var updated = discipline.UpdatedAtUtc;
        discipline.SoftDelete();
        Assert.Equal(updated, discipline.UpdatedAtUtc);
        Assert.Throws<InvalidOperationException>(() => discipline.Rename("Research"));
    }
}
