using HotChocolate;
using HotChocolate.Types;
using Meetings.Application.Queries.GetMeetingDetails;

namespace WebApi.GraphQL.Types;

/// <summary>
/// GraphQL type for Meeting
/// </summary>
public class MeetingType : ObjectType<MeetingDetailsDto>
{
    protected override void Configure(IObjectTypeDescriptor<MeetingDetailsDto> descriptor)
    {
        descriptor.Name("Meeting");
        descriptor.Description("A meeting in the system");

        // ID
        descriptor
            .Field(m => m.Id)
            .Type<NonNullType<UuidType>>()
            .Description("Unique identifier for the meeting");

        // Organizer
        descriptor
            .Field(m => m.OrganizerId)
            .Type<NonNullType<UuidType>>()
            .Description("Meeting organizer user ID");

        // Basic info
        descriptor
            .Field(m => m.Title)
            .Type<NonNullType<StringType>>()
            .Description("Meeting title");

        descriptor
            .Field(m => m.Description)
            .Type<StringType>()
            .Description("Meeting description");

        // Time
        descriptor
            .Field(m => m.StartTime)
            .Type<NonNullType<DateTimeType>>()
            .Description("Scheduled start time");

        descriptor
            .Field(m => m.EndTime)
            .Type<NonNullType<DateTimeType>>()
            .Description("Scheduled end time");

        descriptor
            .Field(m => m.ActualStartTime)
            .Type<DateTimeType>()
            .Description("Actual start time");

        descriptor
            .Field(m => m.ActualEndTime)
            .Type<DateTimeType>()
            .Description("Actual end time");

        // Status
        descriptor
            .Field(m => m.Status)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.MeetingStatus>>>()
            .Description("Meeting status");

        // Location
        descriptor
            .Field(m => m.Location)
            .Type<StringType>()
            .Description("Physical location");

        descriptor
            .Field(m => m.MeetingUrl)
            .Type<StringType>()
            .Description("Online meeting URL");

        // Minutes
        descriptor
            .Field(m => m.Minutes)
            .Type<StringType>()
            .Description("Meeting minutes");

        // Attendees
        descriptor
            .Field(m => m.Attendees)
            .Type<NonNullType<ListType<NonNullType<MeetingAttendeeType>>>>()
            .Description("Meeting attendees");

        // Agenda
        descriptor
            .Field(m => m.AgendaItems)
            .Type<NonNullType<ListType<NonNullType<AgendaItemType>>>>()
            .Description("Meeting agenda items");

        // Action Items
        descriptor
            .Field(m => m.ActionItems)
            .Type<NonNullType<ListType<NonNullType<ActionItemType>>>>()
            .Description("Meeting action items");

        // Timestamps
        descriptor
            .Field(m => m.CreatedAt)
            .Type<NonNullType<DateTimeType>>()
            .Description("When the meeting was created");

        descriptor
            .Field(m => m.UpdatedAt)
            .Type<DateTimeType>()
            .Description("When the meeting was last updated");

        // Relationship via DataLoader
        descriptor
            .Field("organizer")
            .Type<UserType>()
            .ResolveWith<MeetingResolvers>(r => r.GetOrganizer(default!, default!))
            .Description("Meeting organizer user profile");
    }

    private class MeetingResolvers
    {
        public async Task<Users.Application.Queries.GetUserProfile.UserProfileDto?> GetOrganizer(
            [Parent] MeetingDetailsDto meeting,
            WebApi.GraphQL.DataLoaders.UsersDataLoader dataLoader)
        {
            return await dataLoader.LoadAsync(meeting.OrganizerId);
        }
    }
}

/// <summary>
/// GraphQL type for Meeting Attendee
/// </summary>
public class MeetingAttendeeType : ObjectType<MeetingAttendeeDto>
{
    protected override void Configure(IObjectTypeDescriptor<MeetingAttendeeDto> descriptor)
    {
        descriptor.Name("MeetingAttendee");

        descriptor
            .Field(a => a.UserId)
            .Type<NonNullType<UuidType>>();

        descriptor
            .Field(a => a.IsRequired)
            .Type<NonNullType<BooleanType>>();

        descriptor
            .Field(a => a.ResponseStatus)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.AttendeeResponseStatus>>>();

        descriptor
            .Field(a => a.JoinedAt)
            .Type<DateTimeType>();

        descriptor
            .Field(a => a.LeftAt)
            .Type<DateTimeType>();
    }
}

/// <summary>
/// GraphQL type for Agenda Item
/// </summary>
public class AgendaItemType : ObjectType<AgendaItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<AgendaItemDto> descriptor)
    {
        descriptor.Name("AgendaItem");

        descriptor
            .Field(a => a.Id)
            .Type<NonNullType<UuidType>>();

        descriptor
            .Field(a => a.Title)
            .Type<NonNullType<StringType>>();

        descriptor
            .Field(a => a.Description)
            .Type<StringType>();

        descriptor
            .Field(a => a.DurationMinutes)
            .Type<NonNullType<IntType>>();

        descriptor
            .Field(a => a.Order)
            .Type<NonNullType<IntType>>();
    }
}

/// <summary>
/// GraphQL type for Action Item
/// </summary>
public class ActionItemType : ObjectType<ActionItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<ActionItemDto> descriptor)
    {
        descriptor.Name("ActionItem");

        descriptor
            .Field(a => a.Id)
            .Type<NonNullType<UuidType>>();

        descriptor
            .Field(a => a.Description)
            .Type<NonNullType<StringType>>();

        descriptor
            .Field(a => a.AssignedToId)
            .Type<UuidType>();

        descriptor
            .Field(a => a.DueDate)
            .Type<DateTimeType>();

        descriptor
            .Field(a => a.Status)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.ActionItemStatus>>>();

        descriptor
            .Field(a => a.CompletedAt)
            .Type<DateTimeType>();
    }
}
