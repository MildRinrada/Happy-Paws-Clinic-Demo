using HappyPaws.Domain.Common;
using HappyPaws.Domain.Patients;

namespace HappyPaws.UnitTests.Domain.Patients;

/// <summary>
/// The rules of a carer link: who may be removed, and what withdrawing one leaves behind.
/// </summary>
public class PetCarerTests
{

    [Fact]
    public void The_primary_carer_cannot_simply_be_removed()
    {
        var primary = PetOwnership.Create("pet_luna", "cus_1", isPrimary: true);

        // Removing the last carer would orphan the record and, with it, every notification and
        // invoice that hangs off the owner.
        Assert.Throws<DomainException>(() => primary.Revoke(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Withdrawing_a_co_owner_closes_the_link_rather_than_erasing_it()
    {
        var at = DateTimeOffset.UtcNow;
        var link = PetOwnership.Create("pet_luna", "cus_2");

        link.Revoke(at);

        // "ถอนสิทธิ์เข้าถึง ไม่ลบประวัติ" — who could see what, and until when, stays answerable.
        Assert.False(link.IsActive);
        Assert.Equal(at, link.RevokedAt);
    }
}
