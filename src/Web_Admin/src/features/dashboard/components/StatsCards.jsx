import React from 'react';
import { Card, Col, Row, Skeleton, Statistic } from 'antd';
import {
  CalendarOutlined,
  CheckCircleOutlined,
  DollarCircleOutlined,
  ShopOutlined,
  TeamOutlined,
  WalletOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';

const formatNumber = (value, precision) => Number(value || 0).toLocaleString(
  'vi-VN',
  precision
    ? { minimumFractionDigits: precision, maximumFractionDigits: precision }
    : undefined,
);

const StatsCards = ({ data, loading }) => {
  const navigate = useNavigate();
  const bookingStatuses = data?.bookingStatusStats || [];
  const completedBookings = bookingStatuses
    .filter((item) => String(item.status).toLowerCase() === 'completed')
    .reduce((sum, item) => sum + Number(item.count || 0), 0);
  const bookingsInPeriod = bookingStatuses
    .reduce((sum, item) => sum + Number(item.count || 0), 0);
  const completionRate = bookingsInPeriod
    ? (completedBookings / bookingsInPeriod) * 100
    : 0;

  const stats = [
    {
      title: 'GMV hoàn thành',
      value: data?.totalRevenue,
      suffix: '₫',
      icon: <DollarCircleOutlined />,
      color: '#7652B5',
      background: '#F3EDFA',
      path: '/finance/reconciliation',
    },
    {
      title: 'Hoa hồng nền tảng',
      value: data?.totalCommission,
      suffix: '₫',
      icon: <WalletOutlined />,
      color: '#168A68',
      background: '#E8F6F0',
      path: '/finance/transactions',
    },
    {
      title: 'Lịch hẹn mới',
      value: data?.totalBookings,
      icon: <CalendarOutlined />,
      color: '#3977C5',
      background: '#EAF2FC',
      path: '/bookings',
    },
    {
      title: 'Người dùng mới',
      value: data?.totalUsers,
      icon: <TeamOutlined />,
      color: '#C17A2C',
      background: '#FBF1E5',
      path: '/users',
    },
    {
      title: 'Cửa hàng mới',
      value: data?.totalStores,
      icon: <ShopOutlined />,
      color: '#C35C7B',
      background: '#FBEAF0',
      path: '/stores',
    },
    {
      title: 'Tỷ lệ hoàn thành',
      value: completionRate,
      suffix: '%',
      precision: 1,
      icon: <CheckCircleOutlined />,
      color: '#438A5E',
      background: '#EBF5ED',
      path: '/bookings',
    },
  ];

  return (
    <Row gutter={[16, 16]} className="dashboard-stats-grid">
      {stats.map((stat) => (
        <Col xs={24} sm={12} xl={8} key={stat.title}>
          <Card
            className="dashboard-stat-card is-clickable"
            hoverable
            role="link"
            tabIndex={0}
            aria-label={`Xem ${stat.title.toLowerCase()}`}
            onClick={() => navigate(stat.path)}
            onKeyDown={(event) => {
              if (event.key === 'Enter' || event.key === ' ') {
                event.preventDefault();
                navigate(stat.path);
              }
            }}
            styles={{ body: { padding: 18 } }}
          >
            <Skeleton loading={loading} active paragraph={{ rows: 1 }}>
              <div className="dashboard-stat-content">
                <span
                  className="dashboard-stat-icon"
                  style={{ color: stat.color, background: stat.background }}
                  aria-hidden="true"
                >
                  {stat.icon}
                </span>
                <div className="dashboard-stat-copy">
                  <span className="dashboard-stat-title">{stat.title}</span>
                  <Statistic
                    className="dashboard-stat-value"
                    value={stat.value || 0}
                    suffix={stat.suffix}
                    precision={stat.precision}
                    formatter={(value) => formatNumber(value, stat.precision)}
                  />
                </div>
              </div>
            </Skeleton>
          </Card>
        </Col>
      ))}
    </Row>
  );
};

export default StatsCards;
