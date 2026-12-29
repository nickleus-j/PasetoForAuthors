using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using OpineHere.Data;
using OpineHere.Data.entity;
using OpineHere.EntityFramework;
namespace OpineHere.EntityFramework.Tests;

public class PopularityApprovalRepoTest: IDisposable
{
    private readonly OpineContext _context;
    private readonly PopularityApprovalRepo _repo;

    // xUnit creates a new instance of the class for every test
    public PopularityApprovalRepoTest()
    {
        // A unique database name keeps each test isolated
        var options = new DbContextOptionsBuilder<OpineContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new OpineContext(options);
        _repo = new PopularityApprovalRepo(_context);
    }

    public void Dispose() => _context.Dispose();

    // UserId is required; each vote gets its own user
    private static PopularityApproval Vote(Guid postId, bool approved, bool inUse = true) =>
        new()
        {
            PostId = postId,
            UserId = Guid.NewGuid().ToString(),
            IsApproved = approved,
            inUse = inUse
        };

    private async Task SeedAsync(params PopularityApproval[] votes)
    {
        _context.PopularityApproval.AddRange(votes);
        await _context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetApproval_ReturnsOnlyActiveVotesForThePost()
    {
        var postId = Guid.NewGuid();
        var up = Vote(postId, true);
        var down = Vote(postId, false);
        await SeedAsync(up, down,
            Vote(postId, true, inUse: false),
            Vote(Guid.NewGuid(), true));

        var result = await _repo.GetApproval(postId);

        Assert.Equal(2, result.Count());
        Assert.Contains(up, result);
        Assert.Contains(down, result);
    }

    [Fact]
    public async Task GetApproval_UnknownPost_ReturnsEmpty()
    {
        await SeedAsync(Vote(Guid.NewGuid(), true));

        var result = await _repo.GetApproval(Guid.NewGuid());

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetApproval_StringId_ReturnsMatchingVotes()
    {
        var postId = Guid.NewGuid();
        var vote = Vote(postId, true);
        await SeedAsync(vote, Vote(Guid.NewGuid(), true));

        var result = await _repo.GetApproval(postId.ToString());

        Assert.Same(vote, Assert.Single(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task GetApproval_InvalidString_ThrowsFormatException(string postId)
    {
        await Assert.ThrowsAsync<FormatException>(() => _repo.GetApproval(postId));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 0, 3)]
    [InlineData(0, 2, -2)]
    [InlineData(3, 1, 2)]
    [InlineData(2, 2, 0)]
    public async Task GetApprovalScore_ReturnsApprovalsMinusDisapprovals(
        int approvals, int disapprovals, int expected)
    {
        var postId = Guid.NewGuid();
        var votes = Enumerable.Range(0, approvals).Select(_ => Vote(postId, true))
            .Concat(Enumerable.Range(0, disapprovals).Select(_ => Vote(postId, false)))
            .ToArray();
        await SeedAsync(votes);

        var score = await _repo.GetApprovalScore(postId);

        Assert.Equal(expected, score);
    }

    [Fact]
    public async Task GetApprovalScore_IgnoresInactiveAndOtherPosts()
    {
        var postId = Guid.NewGuid();
        await SeedAsync(
            Vote(postId, true),
            Vote(postId, true, inUse: false),
            Vote(postId, false, inUse: false),
            Vote(postId, false, inUse: false),
            Vote(Guid.NewGuid(), false));

        var score = await _repo.GetApprovalScore(postId);

        Assert.Equal(1, score);
    }
}