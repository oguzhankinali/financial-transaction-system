import type { components } from './schema'

type Schemas = components['schemas']

export type Account = Schemas['AccountResponse']
export type AccountPage = Schemas['AccountResponsePagedResult']
export type AccountReport = Schemas['AccountReportResponse']
export type Customer = Schemas['CustomerResponse']
export type CustomerPage = Schemas['CustomerResponsePagedResult']
export type CustomerInput = Required<Schemas['SaveCustomerRequest']>
export type LoginInput = Required<Schemas['LoginRequest']>
export type LoginResult = Schemas['LoginResponse']
export type ReportPeriod = Schemas['ReportPeriod']
export type SortDirection = Schemas['SortDirection']
export type StatusReport = Schemas['StatusReportResponse']
export type SummaryReport = Schemas['ReportSummaryResponse']
export type Transaction = Schemas['TransactionResponse']
export type TransactionPage = Schemas['TransactionResponsePagedResult']
export type TransactionSortField = Schemas['TransactionSortField']
export type TransactionStatus = Schemas['TransactionStatus']
export type TransactionType = Schemas['TransactionType']
