using PSP.DOMAIN.Enums;
using PSP.DOMAIN.Exceptions;
using PSP.DOMAIN.Models;

namespace PSP.DOMAIN.TEST.Models;

public class PaymentLifecycleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);
    private static readonly ProviderResponse Response = new(null, null, "815204", null, null, "00", "Approved");

    private static Payment CreatePayment() =>
        new(Guid.CreateVersion7(), new Money(100, "TRY"), "ORDER-1", CaptureMethod.Manual, PaymentChannel.Web, Now);

    private static PaymentAttempt CreateAttempt() => CreatePayment().StartPaymentAttempt(PaymentMethod.Card, Now);

    private static Transaction CreateTransaction() =>
        new(Guid.CreateVersion7(), TransactionType.Authorization, new Money(100, "TRY"), Now);

    [Fact]
    public void Payment_UsesGivenTime_AndVersion7Id()
    {
        var payment = CreatePayment();

        Assert.Equal(Now, payment.CreatedAt);
        Assert.Equal(Now.AddHours(1), payment.ExpiresAt);
        Assert.Equal(7, payment.Id.Version);
    }

    [Fact]
    public void Expire_AtDeadline_ThrowsWithCode()
    {
        var payment = CreatePayment();

        var ex = Assert.Throws<DomainConflictException>(() => payment.Expire(payment.ExpiresAt));

        Assert.Equal(DomainErrorCodes.PaymentNotExpired, ex.Code);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
    }

    [Fact]
    public void Expire_AfterDeadline_SetsExpired()
    {
        var payment = CreatePayment();

        payment.Expire(payment.ExpiresAt.AddSeconds(1));

        Assert.Equal(PaymentStatus.Expired, payment.Status);
    }

    [Fact]
    public void EnsureConfirmable_AfterDeadline_ThrowsWithCode()
    {
        var payment = CreatePayment();
        payment.EnsureConfirmable(payment.ExpiresAt);

        var ex = Assert.Throws<DomainConflictException>(
            () => payment.EnsureConfirmable(payment.ExpiresAt.AddSeconds(1)));

        Assert.Equal(DomainErrorCodes.PaymentExpired, ex.Code);
    }

    [Fact]
    public void Attempt_CompletedTwice_ThrowsWithCode()
    {
        var attempt = CreateAttempt();
        attempt.Succeed(Now.AddMinutes(1));

        var succeed = Assert.Throws<DomainConflictException>(() => attempt.Succeed(Now));
        var fail = Assert.Throws<DomainConflictException>(() => attempt.Fail("05", "Ret", Now));

        Assert.Equal(DomainErrorCodes.PaymentAttemptAlreadyCompleted, succeed.Code);
        Assert.Equal(DomainErrorCodes.PaymentAttemptAlreadyCompleted, fail.Code);
        Assert.Equal(Now.AddMinutes(1), attempt.CompletedAt);
    }

    [Fact]
    public void Attempt_SecondCard_ThrowsWithCode()
    {
        var attempt = CreateAttempt();
        attempt.SetPaymentCardDetail(new PaymentCardDetail(attempt.Id, "4000000000001000", Now));

        var ex = Assert.Throws<DomainConflictException>(
            () => attempt.SetPaymentCardDetail(new PaymentCardDetail(attempt.Id, "5400000000001003", Now)));

        Assert.Equal(DomainErrorCodes.PaymentAttemptCardAlreadySet, ex.Code);
    }

    [Fact]
    public void Transaction_CompletedTwice_ThrowsWithCode()
    {
        var transaction = CreateTransaction();
        transaction.Fail(Response, Now.AddMinutes(1));

        var succeed = Assert.Throws<DomainConflictException>(() => transaction.Succeed(Response, Now));
        var fail = Assert.Throws<DomainConflictException>(() => transaction.Fail(Response, Now));

        Assert.Equal(DomainErrorCodes.TransactionAlreadyCompleted, succeed.Code);
        Assert.Equal(DomainErrorCodes.TransactionAlreadyCompleted, fail.Code);
        Assert.Equal(Now.AddMinutes(1), transaction.CompletedAt);
    }
}
