import React from 'react';
import { Tag, Typography } from 'antd';
import dayjs from 'dayjs';
import { adminOperationsApi } from '../api/adminOperationsApi';
import OperationalDataPage from './OperationalDataPage';
import { formatDateTime, formatMoney } from './operationFormatters';

const { Text } = Typography;

const columns = [
  { title: 'Cửa hàng', dataIndex: 'storeName', key: 'storeName', render: (name, record) => <div><Text strong>{name || '—'}</Text><br /><Text type="secondary">#{record.storeId}</Text></div> },
  { title: 'Trạng thái cửa hàng', dataIndex: 'isOpen', key: 'isOpen', render: (isOpen) => <Tag color={isOpen ? 'success' : 'default'}>{isOpen ? 'Đang mở' : 'Đã đóng'}</Tag> },
  { title: 'Trạng thái thu phí', dataIndex: 'nextBillingDate', key: 'billingStatus', render: (date) => {
    if (!date) return <Tag>Chưa có lịch</Tag>;
    const overdue = dayjs(date).isBefore(dayjs(), 'day');
    return <Tag color={overdue ? 'error' : 'processing'}>{overdue ? 'Quá hạn' : 'Chưa đến hạn'}</Tag>;
  } },
  { title: 'Số dư ví', dataIndex: 'walletBalance', key: 'walletBalance', align: 'right', render: formatMoney },
  { title: 'Phí ứng dụng hàng tháng', dataIndex: 'monthlyAppFee', key: 'monthlyAppFee', align: 'right', render: formatMoney },
  { title: 'Kỳ thanh toán kế tiếp', dataIndex: 'nextBillingDate', key: 'nextBillingDate', render: formatDateTime },
  { title: 'Thanh toán gần nhất', dataIndex: 'lastBilledAt', key: 'lastBilledAt', render: formatDateTime },
  { title: 'Số tiền lần gần nhất', dataIndex: 'lastBilledAmount', key: 'lastBilledAmount', align: 'right', render: formatMoney },
];

const MonthlyBillingPage = () => (
  <OperationalDataPage
    title="Trạng thái thu phí hàng tháng"
    loadPage={adminOperationsApi.getMonthlyBilling}
    columns={columns}
    statusOptions={[
      { value: 'OVERDUE', label: 'Quá hạn' },
      { value: 'UPCOMING', label: 'Chưa đến hạn' },
    ]}
    rowKey="storeId"
  />
);

export default MonthlyBillingPage;
