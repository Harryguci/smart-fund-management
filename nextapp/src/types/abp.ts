/**
 * ABP Framework TypeScript Type Definitions
 */

// Application Configuration
export interface ApplicationConfiguration {
  localization: LocalizationConfiguration;
  auth: AuthConfiguration;
  setting: SettingConfiguration;
  currentUser: CurrentUser;
  features: FeaturesConfiguration;
  multiTenancy: MultiTenancyConfiguration;
  currentTenant: CurrentTenant;
  timing: TimingConfiguration;
  clock: ClockConfiguration;
}

export interface LocalizationConfiguration {
  values: Record<string, Record<string, string>>;
  languages: LanguageInfo[];
  currentCulture: CurrentCulture;
  defaultResourceName: string;
}

export interface LanguageInfo {
  cultureName: string;
  uiCultureName: string;
  displayName: string;
  flagIcon: string;
}

export interface CurrentCulture {
  displayName: string;
  englishName: string;
  threeLetterIsoLanguageName: string;
  twoLetterIsoLanguageName: string;
  isRightToLeft: boolean;
  cultureName: string;
  name: string;
  nativeName: string;
  dateTimeFormat: DateTimeFormat;
}

export interface DateTimeFormat {
  calendarAlgorithmType: string;
  dateTimeFormatLong: string;
  shortDatePattern: string;
  fullDateTimePattern: string;
  dateSeparator: string;
  shortTimePattern: string;
  longTimePattern: string;
}

export interface AuthConfiguration {
  grantedPolicies: Record<string, boolean>;
}

export interface SettingConfiguration {
  values: Record<string, string>;
}

export interface CurrentUser {
  isAuthenticated: boolean;
  id?: string;
  tenantId?: string;
  userName?: string;
  name?: string;
  surName?: string;
  email?: string;
  emailVerified: boolean;
  phoneNumber?: string;
  phoneNumberVerified: boolean;
  roles: string[];
}

export interface FeaturesConfiguration {
  values: Record<string, string>;
}

export interface MultiTenancyConfiguration {
  isEnabled: boolean;
}

export interface CurrentTenant {
  id?: string;
  name?: string;
  isAvailable: boolean;
}

export interface TimingConfiguration {
  timeZone: TimeZone;
}

export interface TimeZone {
  iana: IanaTimeZone;
  windows: WindowsTimeZone;
}

export interface IanaTimeZone {
  timeZoneName: string;
}

export interface WindowsTimeZone {
  timeZoneId: string;
}

export interface ClockConfiguration {
  kind: string;
}

// Paged Result
export interface PagedResultDto<T> {
  items: T[];
  totalCount: number;
}

// List Result
export interface ListResultDto<T> {
  items: T[];
}

// Entity
export interface EntityDto<TKey = string> {
  id: TKey;
}

// Audited Entity
export interface AuditedEntityDto<TKey = string> extends EntityDto<TKey> {
  creationTime: string;
  creatorId?: string;
  lastModificationTime?: string;
  lastModifierId?: string;
}

// Full Audited Entity
export interface FullAuditedEntityDto<TKey = string> extends AuditedEntityDto<TKey> {
  isDeleted: boolean;
  deleterId?: string;
  deletionTime?: string;
}

// Identity User
export interface IdentityUserDto extends FullAuditedEntityDto {
  tenantId?: string;
  userName: string;
  name?: string;
  surname?: string;
  email: string;
  emailConfirmed: boolean;
  phoneNumber?: string;
  phoneNumberConfirmed: boolean;
  isActive: boolean;
  lockoutEnabled: boolean;
  lockoutEnd?: string;
  concurrencyStamp: string;
}

// Identity Role
export interface IdentityRoleDto extends EntityDto {
  name: string;
  isDefault: boolean;
  isStatic: boolean;
  isPublic: boolean;
  concurrencyStamp: string;
}

// Tenant
export interface TenantDto extends EntityDto {
  name: string;
  concurrencyStamp: string;
}

// Create/Update DTOs
export interface CreateIdentityUserDto {
  userName: string;
  name?: string;
  surname?: string;
  email: string;
  phoneNumber?: string;
  isActive: boolean;
  lockoutEnabled: boolean;
  roleNames: string[];
  password: string;
}

export interface UpdateIdentityUserDto {
  userName: string;
  name?: string;
  surname?: string;
  email: string;
  phoneNumber?: string;
  isActive: boolean;
  lockoutEnabled: boolean;
  roleNames: string[];
  concurrencyStamp: string;
}

export interface CreateTenantDto {
  name: string;
  adminEmailAddress: string;
  adminPassword: string;
}

export interface UpdateTenantDto {
  name: string;
  concurrencyStamp: string;
}

// Error Response
export interface AbpErrorResponse {
  error: {
    code?: string;
    message: string;
    details?: string;
    data?: Record<string, unknown>;
    validationErrors?: ValidationError[];
  };
}

export interface ValidationError {
  message: string;
  members: string[];
}
