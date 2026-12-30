import type { ActivityAction, ApproverRole, FieldType, Priority, RequestStatus } from './types'

export const statusLabels: Record<RequestStatus, string> = {
  Draft: 'Draft',
  Submitted: 'Submitted',
  InReview: 'In review',
  Approved: 'Approved',
  InProgress: 'In progress',
  Completed: 'Completed',
  Rejected: 'Rejected',
  Cancelled: 'Cancelled',
}

export const priorities: Priority[] = ['Low', 'Normal', 'High', 'Urgent']

export const approverRoleLabels: Record<ApproverRole, string> = {
  Manager: 'Manager',
  ITLead: 'IT Lead',
  HRLead: 'HR Lead',
  ProcurementLead: 'Procurement Lead',
  Finance: 'Finance',
}

export const fieldTypeLabels: Record<FieldType, string> = {
  text: 'Short text',
  textarea: 'Long text',
  number: 'Number',
  date: 'Date',
  select: 'List of options',
  checkbox: 'Checkbox',
}

export const activityLabels: Record<ActivityAction, string> = {
  Created: 'created the request',
  Submitted: 'submitted the request',
  StepApproved: 'approved a step',
  Approved: 'completed the final approval',
  Rejected: 'rejected the request',
  Cancelled: 'cancelled the request',
  Assigned: 'assigned the request',
  Started: 'started work',
  Completed: 'completed the request',
}

const dateTime = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' })
const dateOnly = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' })

export function formatDateTime(value: string): string {
  return dateTime.format(new Date(value))
}

/** For calendar dates such as 2027-01-31, which have no time zone. */
export function formatDate(value: string): string {
  return dateOnly.format(new Date(`${value}T00:00:00Z`))
}
