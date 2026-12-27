import React from 'react';
import { Tag, Typography } from 'antd';
import { adminOperationsApi } from '../api/adminOperationsApi';
import OperationalDataPage from './OperationalDataPage';
import { formatDateTime } from './operationFormatters';

const { Text } = Typography;

const columns = [
  { title: 'Mã', dataIndex: 'id', key: 'id', render: (id) => <Text strong>#{id}</Text> },
  { title: 'Người thực hiện', dataIndex: 'actorName', key: 'actorName' },
  { title: 'Hành động', dataIndex: 'action', key: 'action' },
  { title: 'Loại đối tượng', dataIndex: 'targetType', key: 'targetType' },
  { title: 'Mã đối tượng', dataIndex: 'targetId', key: 'targetId' },
  { title: 'Chi tiết', dataIndex: 'details', key: 'details', width: 320, ellipsis: true },
  { title: 'Thời gian', dataIndex: 'occurredAt', key: 'occurredAt', render: formatDateTime },
  { title: 'Kết quả', dataIndex: 'success', key: 'success', render: (success) => <Tag color={success ? 'success' : 'error'}>{success ? 'Thành công' : 'Thất bại'}</Tag> },
  { title: 'Địa chỉ IP', dataIndex: 'ipAddress', key: 'ipAddress' },
];

const AuditLogSearchPage = () => (
  <OperationalDataPage
    title="Tra cứu nhật ký quản trị"
    loadPage={adminOperationsApi.getAuditLogs}
    columns={columns}
    actionFilter
    dateRangeFilter
  />
);

export default AuditLogSearchPage;
