namespace WayanadDiaries.Api.Services;

/// <summary>
/// Abstraction over the platform-fee payment collection. Real implementation should be
/// Razorpay (Stripe does not onboard new Indian merchants for domestic collection).
/// Swap StubPaymentGateway for a RazorpayPaymentGateway once KYC is approved —
/// nothing in the booking flow needs to change.
/// </summary>
public interface IPaymentGateway
{
    Task<bool> CaptureFeeAsync(Guid bookingId, decimal amount);
    Task<bool> RefundFeeAsync(Guid bookingId, decimal amount);
}

/// <summary>Always "succeeds" without moving real money — lets the booking flow run end-to-end pre-KYC.</summary>
public class StubPaymentGateway : IPaymentGateway
{
    public Task<bool> CaptureFeeAsync(Guid bookingId, decimal amount) => Task.FromResult(true);
    public Task<bool> RefundFeeAsync(Guid bookingId, decimal amount) => Task.FromResult(true);
}
