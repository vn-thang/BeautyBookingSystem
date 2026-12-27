import React from 'react';
import { Tag, Typography } from 'antd';
import { adminOperationsApi } from '../api/adminOperationsApi';
import OperationalDataPage from './OperationalDataPage';
import { formatDateTime, formatMoney } from './operationFormatters';

const { Text } = Typography;

const statusOptions = ['PENDING', 'PAID', 'FAILED', 'REFUNDED', 'CANCELLED']
  .map((value) => ({ value, label: value }));

const statusColor = (status) => ({
  PAID: 'success',
  REFUNDED: 'purple',
  FAILED: 'error',
  CANCELLED: 'default',
}[String(status).toUpperCase()] || 'processing');

const columns = [
  { title: 'Mã thanh toán', dataIndex: 'id', key: 'id', render: (id) => <Text strong>#{id}</Text> },
  { title: 'Mã lịch hẹn', dataIndex: 'bookingId', key: 'bookingId' },
  { title: 'Cửa hàng', dataIndex: 'storeName', key: 'storeName', render: (name, record) => <div><Text strong>{name || '—'}</Text><br /><Text type="secondary">#{record.storeId}</Text></div> },
  { title: 'Khách hàng', dataIndex: 'customerName', key: 'customerName' },
  { title: 'Số tiền', dataIndex: 'amount', key: 'amount', align: 'right', render: formatMoney },
  { title: 'Phương thức', dataIndex: 'paymentMethod', key: 'paymentMethod' },
  { title: 'Loại', dataIndex: 'paymentType', key: 'paymentType' },
  { title: 'Trạng thái', dataIndex: 'status', key: 'status', render: (status) => <Tag color={statusColor(status)}>{status || '—'}</Tag> },
  { title: 'Tạo lúc', dataIndex: 'createdAt', key: 'createdAt', render: formatDateTime },
  { title: 'Đã thanh toán', dataIndex: 'paidAt', key: 'paidAt', render: formatDateTime },
  { title: 'Mã giao dịch', dataIndex: 'transactionId', key: 'transactionId' },
  { title: 'Mã VNPay', dataIndex: 'vnpTransactionNo', key: 'vnpTransactionNo' },
  { title: 'Hoàn tiền lúc', dataIndex: 'refundedAt', key: 'refundedAt', render: formatDateTime },
  { title: 'Mã giao dịch hoàn', dataIndex: 'refundTransactionId', key: 'refundTransactionId' },
  { title: 'Phản hồi hoàn tiền', dataIndex: 'refundResponseMessage', key: 'refundResponseMessage' },
  { title: 'Lý do hoàn tiền', dataIndex: 'refundReason', key: 'refundReason' },
];

const PaymentReconciliationPage = () => (
  <OperationalDataPage
    title="Đối soát thanh toán"
    loadPage={adminOperationsApi.getPayments}
    columns={columns}
    statusOptions={statusOptions}
    dateRangeFilter
  />
);

export default PaymentReconciliationPage;
