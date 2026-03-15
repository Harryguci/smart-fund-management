using System;
using System.Collections.Generic;
using System.Linq;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Providers;

public class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly IEnumerable<IPaymentGateway> _gateways;

    public PaymentGatewayFactory(IEnumerable<IPaymentGateway> gateways)
    {
        _gateways = gateways;
    }

    public IPaymentGateway GetGateway(PaymentProviderType providerType)
    {
        var gateway = _gateways.FirstOrDefault(g => g.ProviderType == providerType);
        
        if (gateway == null)
        {
            throw new NotSupportedException($"Payment provider {providerType} is not supported.");
        }

        return gateway;
    }
}
