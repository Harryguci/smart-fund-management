using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace InvestorProfileService.Investors;

public sealed class InvestorStatusChangedIntegrationPublisher :
    IDistributedEventHandler<InvestorStatusChangedEvent>,
    ITransientDependency
{
    private readonly IRepository<Investor, Guid> _investorRepository;
    private readonly IDistributedEventBus _distributedEventBus;

    public InvestorStatusChangedIntegrationPublisher(
        IRepository<Investor, Guid> investorRepository,
        IDistributedEventBus distributedEventBus)
    {
        _investorRepository = investorRepository;
        _distributedEventBus = distributedEventBus;
    }

    public async Task HandleEventAsync(InvestorStatusChangedEvent eventData)
    {
        var investor = await _investorRepository.GetAsync(eventData.InvestorId);
        if (investor.UserId == Guid.Empty)
        {
            return;
        }

        await _distributedEventBus.PublishAsync(new InvestorStatusChangedIntegrationEvent
        {
            InvestorId = eventData.InvestorId,
            UserId = investor.UserId,
            OldStatus = eventData.OldStatus.ToString(),
            NewStatus = eventData.NewStatus.ToString(),
            ChangedAt = eventData.ChangedAt
        });
    }
}
