import React from 'react';
import { Row, Col, Statistic, Typography } from 'antd';
import { ShopOutlined, DollarOutlined, CalendarOutlined, RightOutlined, ExclamationCircleOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router-dom'; 
import SectionCard from '../../../components/SectionCard';

const { Text } = Typography;

const PendingActions = ({ data }) => {
    const navigate = useNavigate();

    const actions = [
        {
            title: 'Cửa hàng chờ duyệt',
            count: data?.pendingStores ?? 0,
            icon: <ShopOutlined />,
            color: '#3977C5',
            path: '/stores'
        },
        {
            title: 'Lịch hẹn chờ xác nhận',
            count: data?.pendingBookings ?? 0,
            icon: <CalendarOutlined />,
            color: '#C17A2C',
            path: '/bookings'
        },
        {
            title: 'Yêu cầu rút tiền',
            count: data?.pendingPayouts ?? 0,
            icon: <DollarOutlined />,
            color: '#168A68',
            path: '/finance/withdrawals'
        }
    ];

    return (
        <SectionCard 
            title="Việc cần xử lý ngay" 
            icon={<ExclamationCircleOutlined style={{ color: '#f59e0b' }} />}
            style={{ marginBottom: 0 }}
        >
            <Row gutter={[14, 14]}>
                {actions.map((item, index) => (
                    <Col xs={24} md={8} key={index}>
                        <button
                            type="button"
                            className="dashboard-action-tile"
                            aria-label={`Mở ${item.title}, ${item.count} mục`}
                            onClick={() => navigate(item.path)}
                        >
                            <span className="dashboard-action-copy">
                                <span className="dashboard-action-icon" style={{ color: item.color }}>
                                    {item.icon}
                                </span>
                                <span className="dashboard-action-label">
                                    <Text strong>
                                        {item.title}
                                    </Text>
                                    <Text type="secondary">Cần xử lý</Text>
                                </span>
                            </span>
                            <span className="dashboard-action-count">
                                <Statistic value={item.count} />
                                <RightOutlined />
                            </span>
                        </button>
                    </Col>
                ))}
            </Row>
        </SectionCard>
    );
};

export default PendingActions;