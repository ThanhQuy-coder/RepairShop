import apiClient from './apiClient';
import type {
  Ticket,
  CreateTicketRequest,
  StatusHistoryItem,
  PublicTicketTracking,
  PublicQuote,
  TicketDetail,
  TicketPartUsed,
  TicketImage,
} from '../types/ticket.types';
import type { PagedResponse } from '../types/common.types';
import type { TicketListItem, TicketListFilters } from '../types/ticket.types';
import type { InspectionResponse, InspectionTemplate, InspectionType, InspectionItem } from '../types/inspection.types';

export const ticketService = {
  getById: (id: string) => apiClient.get<TicketDetail>(`/tickets/${id}`).then((res) => res.data),

  getByCustomerId: (customerId: string) =>
    apiClient.get<TicketListItem[]>(`/customers/${customerId}/tickets`).then((res) => res.data),

  create: (payload: CreateTicketRequest) =>
    apiClient.post<Ticket>('/tickets', payload).then((res) => res.data),

  assignTechnician: (ticketId: string, technicianId: string, note?: string) =>
    apiClient
      .patch<Ticket>(`/tickets/${ticketId}/assign-technician`, { technicianId, note })
      .then((res) => res.data),

  uploadImage: (ticketId: string, formData: FormData) =>
    apiClient
      .post(`/tickets/${ticketId}/images`, formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
      .then((res) => res.data),

  getStatusHistory: (ticketId: string) =>
    apiClient
      .get<StatusHistoryItem[]>(`/tickets/${ticketId}/status-history`)
      .then((res) => res.data),

  trackByCode: (ticketCode: string) =>
    apiClient
      .get<PublicTicketTracking>(`/public/tickets/${ticketCode}/tracking`)
      .then((res) => res.data),

  approvePublicQuote: (ticketCode: string, quoteId: string, phone?: string) =>
    apiClient
      .patch<PublicQuote>(
        `/public/tickets/${encodeURIComponent(ticketCode)}/quotes/${quoteId}/approve`,
        { phone: phone?.trim() || null }
      )
      .then((res) => res.data),

  rejectPublicQuote: (
    ticketCode: string,
    quoteId: string,
    rejectReason: string,
    phone?: string
  ) =>
    apiClient
      .patch<PublicQuote>(
        `/public/tickets/${encodeURIComponent(ticketCode)}/quotes/${quoteId}/reject`,
        { phone: phone?.trim() || null, rejectReason }
      )
      .then((res) => res.data),

  list: (filters: TicketListFilters) =>
    apiClient
      .get<PagedResponse<TicketListItem>>('/tickets', { params: filters })
      .then((res) => res.data),

  getImages: (ticketId: string) =>
    apiClient.get<TicketImage[]>(`/tickets/${ticketId}/images`).then((res) => res.data),

  startDiagnosis: (ticketId: string) =>
    apiClient.patch<TicketDetail>(`/tickets/${ticketId}/start-diagnosis`).then((res) => res.data),

  submitDiagnosis: (
    ticketId: string,
    payload: {
      diagnosisResult: string;
      rootCause?: string;
      recommendedRepair?: string;
      requiredPartsNote?: string;
      technicalNote?: string;
      diagnosisSymptomIds?: string[];
      diagnosisResultOther?: string;
      requiredPartIds?: string[];
      recommendedServiceIds?: string[];
    }
  ) =>
    apiClient
      .patch<TicketDetail>(`/tickets/${ticketId}/diagnosis`, payload)
      .then((res) => res.data),

  addRepairNote: (ticketId: string, note: string) =>
    apiClient.post(`/tickets/${ticketId}/repair-notes`, { note }),

  usePart: (ticketId: string, partId: string, quantity: number) =>
    apiClient
      .post<TicketPartUsed>(`/tickets/${ticketId}/parts`, { partId, quantity })
      .then((res) => res.data),

  recordCompletionNotes: (ticketId: string, completionNotes: string) =>
    apiClient.patch(`/tickets/${ticketId}/completion-notes`, { completionNotes }),

  startQualityCheck: (ticketId: string) =>
    apiClient.patch<TicketDetail>(`/tickets/${ticketId}/start-qa`).then((res) => res.data),

  passQualityCheck: (
    ticketId: string,
    payload: {
      functionalCheckNotes: string;
      cosmeticCheckNotes: string;
      originalIssueResolvedNotes: string;
    }
  ) =>
    apiClient.patch<TicketDetail>(`/tickets/${ticketId}/qa-pass`, payload).then((res) => res.data),

  failQualityCheck: (ticketId: string, failureReason: string) =>
    apiClient
      .patch<TicketDetail>(`/tickets/${ticketId}/qa-fail`, { failureReason })
      .then((res) => res.data),

  getInspectionTemplates: (ticketId: string, type: InspectionType) =>
    apiClient.get<InspectionTemplate[]>(`/tickets/${ticketId}/inspection-templates/${type}`).then((res) => res.data),

  getInspection: (ticketId: string, type: InspectionType) =>
    apiClient.get<InspectionResponse>(`/tickets/${ticketId}/inspections/${type}`).then((res) => res.data),

  saveInspection: (ticketId: string, type: InspectionType, items: InspectionItem[]) =>
    apiClient.put<InspectionResponse>(`/tickets/${ticketId}/inspections/${type}`, { items }).then((res) => res.data),

  createInvoice: (ticketId: string, paymentMethod: 'Cash' | 'Transfer') =>
    apiClient.post(`/tickets/${ticketId}/invoice`, { paymentMethod }),

  deliver: (ticketId: string, deliveryNote?: string) =>
    apiClient
      .patch<TicketDetail>(`/tickets/${ticketId}/deliver`, { deliveryNote })
      .then((res) => res.data),

  createWarranty: (ticketId: string, warrantyPackageId: string) =>
    apiClient.post(`/tickets/${ticketId}/warranty`, { warrantyPackageId }),
};
