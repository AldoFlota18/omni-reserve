using NSubstitute;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Application.Reservations.Commands.CreateReservation;
using OmniReserve.Domain.Entities;
using Xunit;

namespace OmniReserve.UnitTests;

public class CreateReservationCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenValidCommand_ReturnsNewReservationId()
    {
        var reservationRepoMock = Substitute.For<IReservationRepository>();
        reservationRepoMock
            .IsRoomAvailableAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>())
            .Returns(true);

        var handler = new CreateReservationCommandHandler(reservationRepoMock);

        var command = new CreateReservationCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(3));

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result);
        await reservationRepoMock.Received(2).AddAsync(Arg.Any<Reservation>());
    }
}