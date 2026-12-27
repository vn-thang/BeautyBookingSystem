import React, { useState } from 'react';
import { Button, Popconfirm, Tag, Typography, message } from 'antd';
import { ReloadOutlined } from '@ant-design/icons';
import { adminOperationsApi } from '../api/adminOperationsApi';
import OperationalDataPage from './OperationalDataPage';
import { formatDateTime } from './operationFormatters';

const { Text } = Typography;

const isFailed = (status) => ['FAILED', 'FAILURE', 'DELIVERY_FAILED'].includes(String(status || '').toUpperCase());

const NotificationDeliveryPage = () => {
  const [retryingId, setRetryingId] = useState(null);
  const [refreshToken, setRefreshToken] = useState(0);

  const retryDelivery = async (record) => {
    setRetryingId(record.id);
    try {
      const response = await adminOperationsApi.retryNotificationDelivery(record.id);
      if (response?.success === false) {
        throw new Error(response.message || 'Không thể gửi lại thông báo.');
      }
      message.success('Đã yêu cầu gửi lại thông báo.');
      setRefreshToken((value) => value + 1);
    } catch (error) {
      message.error(error?.response?.data?.message || error.message || 'Không thể gửi lại thông báo.');
    } finally {
      setRetryingId(null);
    }
  };

  const columns = [
    { title: 'Mã', dataIndex: 'id', key: 'id', render: (id) => <Text strong>#{id}</Text> },
    { title: 'Người nhận', dataIndex: 'userName', key: 'userName', render: (name, record) => <div><Text strong>{name || '—'}</Text><br /><Text type="secondary">ID: {record.userId}</Text></div> },
    { title: 'Tiêu đề', dataIndex: 'title', key: 'title' },
    { title: 'Nội dung', dataIndex: 'message', key: 'message', width: 280, ellipsis: true },
    { title: 'Loại', dataIndex: 'type', key: 'type' },
    { title: 'Trạng thái gửi', dataIndex: 'pushStatus', key: 'pushStatus', render: (status) => <Tag color={isFailed(status) ? 'error' : 'processing'}>{status || '—'}</Tag> },
    { title: 'Số lần thử', dataIndex: 'attemptCount', key: 'attemptCount', align: 'center' },
    { title: 'Lỗi gần nhất', dataIndex: 'lastError', key: 'lastError', width: 260, ellipsis: true },
    { title: 'Tạo lúc', dataIndex: 'createdAt', key: 'createdAt', render: formatDateTime },
    { title: 'Thử gần nhất', dataIndex: 'lastAttemptAt', key: 'lastAttemptAt', render: formatDateTime },
    { title: 'Đã gửi lúc', dataIndex: 'sentAt', key: 'sentAt', render: formatDateTime },
  ];

  return (
    <OperationalDataPage
      title="Lỗi gửi thông báo"
      loadPage={adminOperationsApi.getNotificationDeliveries}
      columns={columns}
      statusOptions={[
        { value: 'FAILED', label: 'Thất bại' },
        { value: 'SENT', label: 'Đã gửi' },
        { value: 'PENDING', label: 'Đang chờ' },
      ]}
      refreshToken={refreshToken}
      renderActions={(record) => (
        <Popconfirm
          title="Gửi lại thông báo?"
          description="Hệ thống sẽ thử gửi thông báo này thêm một lần."
          okText="Gửi lại"
          cancelText="Hủy"
          onConfirm={() => retryDelivery(record)}
          disabled={!isFailed(record.pushStatus) || retryingId === record.id}
        >
          <Button
            type="primary"
            ghost
            icon={<ReloadOutlined />}
            loading={retryingId === record.id}
            disabled={!isFailed(record.pushStatus) || retryingId !== null}
          >
            Thử lại
          </Button>
        </Popconfirm>
      )}
    />
  );
};

export default NotificationDeliveryPage;
