export interface AccountStatusResponse {
  customerId: string;
  accountStatus: string;
  balance: number;
  availableCredit: number;
  canCreateServiceRequest: boolean;
  correlationId: string;
  checkedAtUtc: string;
}

export interface CreateServiceRequestRequest {
  customerId: string;
  serviceType: string;
  description: string;
}

export interface CreateServiceRequestResponse {
  serviceRequestId: string;
  customerId: string;
  serviceType: string;
  status: string;
  correlationId: string;
  createdAtUtc: string;
}

export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
  correlationId?: string;
}
