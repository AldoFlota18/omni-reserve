using NSubstitute;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Application.Reservations.Commands.CreateReservation;
using OmniReserve.Domain.Entities;
using OmniReserve.Domain.Enums;
using Xunit;

namespace OmniReserve.UnitTests;

public class CreateReservationCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenValidCommand_ReturnsNewReservationId()
    {
        var reservationRepoMock = Substitute.For<IReservationRepository>();
        var roomRepoMock = Substitute.For<IRoomRepository>();

        var room = new Room("101", RoomType.Single, 100m);

        reservationRepoMock
            .IsRoomAvailableAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>())
            .Returns(true);

        roomRepoMock
            .GetByIdAsync(Arg.Any<Guid>())
            .Returns(room);

        var handler = new CreateReservationCommandHandler(reservationRepoMock, roomRepoMock);

        var command = new CreateReservationCommand(
            Guid.NewGuid(),
            room.Id,
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(3));

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result);
        await reservationRepoMock.Received(1).AddAsync(Arg.Any<Reservation>());
    }

    [Fact]
    public async Task Handle_WhenRoomIsNotAvailable_ThrowsException()
    {
        var reservationRepoMock = Substitute.For<IReservationRepository>();
        var roomRepoMock = Substitute.For<IRoomRepository>();

        var room = new Room("101", RoomType.Single, 100m);

        roomRepoMock
            .GetByIdAsync(Arg.Any<Guid>())
            .Returns(room);

        reservationRepoMock
            .IsRoomAvailableAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>())
            .Returns(false);

        var handler = new CreateReservationCommandHandler(reservationRepoMock, roomRepoMock);

        var command = new CreateReservationCommand(
            Guid.NewGuid(),
            room.Id,
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(3));

        var act = () => handler.Handle(command, CancellationToken.None);

        await Assert.ThrowsAsync<Exception>(act);
        await reservationRepoMock.DidNotReceive().AddAsync(Arg.Any<Reservation>());
    }
}