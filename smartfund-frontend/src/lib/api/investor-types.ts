export type AddressDto = {
  street?: string;
  city?: string;
  province?: string;
  postalCode?: string;
  country?: string;
};

export type InvestorDto = {
  id: string;
  userId: string;
  fullName: string;
  dateOfBirth: string;
  identityNumber: string;
  email: string;
  phone: string;
  address?: AddressDto;
  status:
    | "Pending"
    | "Active"
    | "Suspended"
    | "Inactive"
    | "RequiresKyc"
    | "ComplianceReview";
  creationTime: string;
};

export type BankAccountDto = {
  id: string;
  investorId: string;
  bankName: string;
  accountNumber: string;
  accountHolderName: string;
  branch?: string;
  swiftCode?: string;
  isDefault: boolean;
  status: "Pending" | "Active" | "Failed" | "Inactive";
};

export type UpdateInvestorDto = {
  phone: string;
  address?: AddressDto;
};

export type CreateBankAccountDto = {
  bankName: string;
  accountNumber: string;
  accountHolderName: string;
  branch?: string;
  swiftCode?: string;
};

export type PagedResultDto<T> = {
  items: T[];
  totalCount: number;
};
