import axiosClient from '../../../api/axiosClient';

export const adminOperationsApi = {
  getPayments: (params) => axiosClient.get('/api/admin/payments', { params }),
  getMonthlyBilling: (params) => axiosClient.get('/api/admin/billing/monthly', { params }),
  getNotificationDeliveries: (params) => axiosClient.get('/api/admin/notifications/delivery', { params }),
  retryNotificationDelivery: (id) => axiosClient.post(`/api/admin/notifications/delivery/${id}/retry`),
  getAuditLogs: (params) => axiosClient.get('/api/admin/audit-logs', { params }),
};
