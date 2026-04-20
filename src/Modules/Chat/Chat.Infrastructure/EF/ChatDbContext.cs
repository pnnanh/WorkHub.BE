using BuildingBlocks.Persistence;
using Chat.Application;
using Chat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using ChatRoomAggregate = Chat.Domain.Aggregates.ChatRoom;
using MessageAggregate = Chat.Domain.Aggregates.Message;

namespace Chat.Infrastructure.EF;

public sealed class ChatDbContext : DbContext, IChatUnitOfWork
{
    private readonly IOrganizationContext _organizationContext;

    public Guid? CurrentOrganizationId => _organizationContext.OrganizationId;
    public bool HasOrganizationContext => _organizationContext.HasOrganizationContext;

    public DbSet<ChatRoomAggregate> ChatRooms => Set<ChatRoomAggregate>();
    public DbSet<MessageAggregate> Messages => Set<MessageAggregate>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<MessageReaction> MessageReactions => Set<MessageReaction>();

    public ChatDbContext(DbContextOptions<ChatDbContext> options, IOrganizationContext organizationContext) : base(options)
    {
        _organizationContext = organizationContext;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("chat");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChatDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        modelBuilder.ApplyOrganizationQueryFilters(this);
        base.OnModelCreating(modelBuilder);
    }
}
