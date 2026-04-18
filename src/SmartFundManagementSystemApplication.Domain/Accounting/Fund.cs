using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartFundManagementSystemApplication.Domain.Accounting
{
    public class Fund : FullAuditedAggregateRoot<Guid>
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Currency { get; set; } = "VND";
        public bool IsActive { get; set; } = true;
        
        public virtual ICollection<FundShareClass> ShareClasses { get; set; } = new List<FundShareClass>();
        
        protected Fund() { }
        
        public Fund(Guid id, string code, string name, string currency = "VND")
            : base(id)
        {
            Code = code;
            Name = name;
            Currency = currency;
        }
    }
}
