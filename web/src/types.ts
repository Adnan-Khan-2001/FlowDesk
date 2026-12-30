/** Shapes returned by the API. See docs/api.md. */

export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface UserRef {
  id: string
  displayName: string
}

export type RequestStatus =
  | 'Draft'
  | 'Submitted'
  | 'InReview'
  | 'Approved'
  | 'InProgress'
  | 'Completed'
  | 'Rejected'
  | 'Cancelled'

export type Priority = 'Low' | 'Normal' | 'High' | 'Urgent'

export type ApproverRole = 'Manager' | 'ITLead' | 'HRLead' | 'ProcurementLead' | 'Finance'

export type RequestAction = 'Edit' | 'Submit' | 'Cancel' | 'Approve' | 'Reject' | 'Assign' | 'Start' | 'Complete'

export type ActivityAction =
  | 'Created'
  | 'Submitted'
  | 'StepApproved'
  | 'Approved'
  | 'Rejected'
  | 'Cancelled'
  | 'Assigned'
  | 'Started'
  | 'Completed'

export type FieldType = 'text' | 'textarea' | 'number' | 'date' | 'select' | 'checkbox'

export interface FormField {
  key: string
  label: string
  type: FieldType
  required?: boolean
  maxLength?: number | null
  min?: number | null
  max?: number | null
  options?: string[] | null
}

export interface RequestType {
  id: string
  name: string
  active: boolean
  version: number
  dueHours: number
  formSchema: { fields: FormField[] }
  steps: { sequence: number; approverRole: ApproverRole }[]
}

export type Answer = string | number | boolean | null
export type Payload = Record<string, Answer>

export interface RequestSummary {
  id: string
  number: number
  typeName: string
  priority: Priority
  status: RequestStatus
  requester: UserRef
  assignee: UserRef | null
  createdAt: string
  submittedAt: string | null
  dueAt: string | null
  isOverdue: boolean
}

export interface ApprovalStep {
  sequence: number
  approverRole: ApproverRole
  isCurrent: boolean
  decision: 'Approved' | 'Rejected' | null
  decidedBy: UserRef | null
  comment: string | null
  decidedAt: string | null
}

export interface RequestDetail extends RequestSummary {
  typeId: string
  version: number
  completedAt: string | null
  formSchema: { fields: FormField[] }
  payload: Payload
  steps: ApprovalStep[]
  timeline: { action: ActivityAction; actor: UserRef; at: string }[]
  allowedActions: RequestAction[]
  rowVersion: string
}

export interface Notification {
  id: string
  requestId: string
  message: string
  createdAt: string
  readAt: string | null
}

export interface Dashboard {
  total: number
  open: number
  overdue: number
  medianCycleHours: number | null
  byStatus: { status: RequestStatus; count: number }[]
  byType: { typeId: string; name: string; count: number }[]
}
