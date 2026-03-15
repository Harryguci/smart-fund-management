using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Interfaces;

public interface IPaymentGatewayFactory
{
    IPaymentGateway GetGateway(PaymentProviderType providerType);
}
