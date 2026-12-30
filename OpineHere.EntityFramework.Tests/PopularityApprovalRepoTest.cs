using System;
using System.Collections.Generic;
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

    public PopularityApprovalRepoTest()
    {
        var options = new DbContextOptionsBuilder<OpineContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new OpineContext(options);
        _repo = new PopularityApprovalRepo(_context);
    }

    public void Dispose() => _context.Dispose();

    private static PopularityApproval Vote(
        Guid postId, bool approved, bool inUse = true, string userId = null) =>
        new()
        {
            PostId = postId,
            UserId = userId ?? Guid.NewGuid().ToString(),
            IsApproved = approved,
            inUse = inUse
        };
    private async Task SeedAsync(params PopularityApproval[] votes)
    {
        _context.PopularityApproval.AddRange(votes);
        await _context.SaveChangesAsync();
    }
// AsNoTracking reads what was actually saved, not the tracked instances,
    // so these assertions fail if the repo forgets to call SaveChangesAsync.
    private Task<List<PopularityApproval>> SavedVotesAsync() =>
        _context.PopularityApproval.AsNoTracking().ToListAsync();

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
     // ---------- Vote ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Vote_NewUser_SavesActiveVote(bool approved)
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();

        await _repo.Vote(postId, userId, approved);

        var saved = Assert.Single(await SavedVotesAsync());
        Assert.Equal(postId, saved.PostId);
        Assert.Equal(userId, saved.UserId);
        Assert.Equal(approved, saved.IsApproved);
        Assert.True(saved.inUse);
    }

    [Theory]
    [InlineData(true, false, true)]   // change up to down
    [InlineData(false, true, true)]   // change down to up
    [InlineData(true, true, true)]    // same vote again
    [InlineData(true, false, false)]  // reactivate with a different value
    [InlineData(false, false, false)] // reactivate with the same value
    public async Task Vote_ExistingVote_UpdatesWithoutDuplicating(
        bool initialApproved, bool newApproved, bool initialInUse)
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        await SeedAsync(Vote(postId, initialApproved, initialInUse, userId));

        await _repo.Vote(postId, userId, newApproved);

        var saved = Assert.Single(await SavedVotesAsync());
        Assert.Equal(newApproved, saved.IsApproved);
        Assert.True(saved.inUse);
    }

    [Fact]
    public async Task Vote_DoesNotChangeOtherUsersOrPosts()
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        var otherUser = Vote(postId, true);
        var otherPost = Vote(Guid.NewGuid(), true, userId: userId);
        await SeedAsync(otherUser, otherPost);

        await _repo.Vote(postId, userId, false);

        var saved = await SavedVotesAsync();
        Assert.Equal(3, saved.Count);
        Assert.True(Assert.Single(saved, v => v.UserId == otherUser.UserId).IsApproved);
        Assert.True(Assert.Single(saved, v => v.PostId == otherPost.PostId).IsApproved);
    }

    // ---------- Unvote ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Unvote_ActiveVote_DeactivatesButKeepsRecord(bool approved)
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        await SeedAsync(Vote(postId, approved, userId: userId));

        await _repo.Unvote(postId, userId);

        var saved = Assert.Single(await SavedVotesAsync());
        Assert.False(saved.inUse);
        Assert.Equal(approved, saved.IsApproved);
    }

    [Fact]
    public async Task Unvote_AlreadyInactive_StaysInactive()
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        await SeedAsync(Vote(postId, true, inUse: false, userId: userId));

        await _repo.Unvote(postId, userId);

        Assert.False(Assert.Single(await SavedVotesAsync()).inUse);
    }

    [Fact]
    public async Task Unvote_NoMatchingVote_ThrowsAndChangesNothing()
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        await SeedAsync(
            Vote(postId, true),
            Vote(Guid.NewGuid(), true, userId: userId));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _repo.Unvote(postId, userId));

        Assert.Equal("Approval/Disapproval was not found", ex.Message);
        Assert.All(await SavedVotesAsync(), v => Assert.True(v.inUse));
    }

    // ---------- HasUserVoted ----------

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    public async Task HasUserVoted_DependsOnlyOnWhetherVoteIsActive(
        bool approved, bool inUse, bool expected)
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        await SeedAsync(Vote(postId, approved, inUse, userId));

        Assert.Equal(expected, await _repo.HasUserVoted(postId, userId));
    }

    [Fact]
    public async Task HasUserVoted_OtherUserOrPost_ReturnsFalse()
    {
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString();
        await SeedAsync(
            Vote(postId, true),
            Vote(Guid.NewGuid(), true, userId: userId));

        Assert.False(await _repo.HasUserVoted(postId, userId));
    }

    [Fact]
    public async Task HasUserVoted_QueryFails_ReturnsFalse()
    {
        _context.Dispose(); // forces the query to throw

        Assert.False(await _repo.HasUserVoted(Guid.NewGuid(), "user"));
    }
}