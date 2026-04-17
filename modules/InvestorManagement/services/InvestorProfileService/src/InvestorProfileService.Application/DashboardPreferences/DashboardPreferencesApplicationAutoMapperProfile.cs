using AutoMapper;
using InvestorProfileService.Domain.DashboardPreferences;

namespace InvestorProfileService.Application.DashboardPreferences
{
    public class DashboardPreferencesApplicationAutoMapperProfile : Profile
    {
        public DashboardPreferencesApplicationAutoMapperProfile()
        {
            CreateMap<DashboardPreferences, DashboardPreferencesDto>();
            CreateMap<UpdateDashboardPreferencesDto, DashboardPreferences>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
        }
    }
}
