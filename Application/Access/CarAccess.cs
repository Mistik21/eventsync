using eventsynс.Domain.Entities;

namespace eventsynс.Application.Access;

public class CarAccess
{
    public static void RequireDriver(Car car, Guid currentUserId)
    {
        if (!car.IsDriver(currentUserId)) 
            throw new UnauthorizedAccessException();
    }
}