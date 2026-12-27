import React, { useState, useEffect, useCallback } from 'react';
import { Alert, Button, DatePicker, Row, Col, Space } from 'antd';
import { ReloadOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';

import { dashboardApi } from '../api/dashboardApi';
import StatsCards from '../components/StatsCards'; 
import RevenueChart from '../components/RevenueChart';
import TopStores from '../components/TopStores';
import StatusPieChart from '../components/StatusPieChart';
import PendingActions from '../components/PendingActions';
import PageHeader from '../../../components/PageHeader';

const { RangePicker } = DatePicker;

const DashboardPage = () => {
    const [loading, setLoading] = useState(false);
    const [dashboardData, setDashboardData] = useState(null);
    const [errorMessage, setErrorMessage] = useState('');
    const [dateRange, setDateRange] = useState([dayjs().subtract(30, 'day'), dayjs()]);

    const fetchDashboardData = useCallback(async (dates) => {
        setLoading(true);
        setErrorMessage('');
        try {
            const fromDate = (dates && dates[0]) ? dates[0].startOf('day').format('YYYY-MM-DDTHH:mm:ss') : undefined;
            const toDate = (dates && dates[1]) ? dates[1].endOf('day').format('YYYY-MM-DDTHH:mm:ss') : undefined;

            const res = await dashboardApi.getStatistics(fromDate, toDate);
            if (res) { 
                setDashboardData(res.data || res); 
            }
        } catch (error) {
            setErrorMessage(
                error.response?.data?.message || 'Không thể tải dữ liệu tổng quan hệ thống.',
            );
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchDashboardData(dateRange);
    }, [dateRange, fetchDashboardData]);

    return (
        <div className="dashboard-page">
            <PageHeader
                title="Tổng quan hệ thống"
                extra={
                    <Space className="dashboard-toolbar" wrap>
                        <span className="dashboard-date-label">Thời gian</span>
                        <RangePicker 
                            size="middle"
                            value={dateRange}
                            onChange={(dates) => setDateRange(dates)}
                            allowClear
                            format="DD/MM/YYYY"
                        />
                        <Button
                            icon={<ReloadOutlined />}
                            loading={loading}
                            onClick={() => fetchDashboardData(dateRange)}
                        >
                            Làm mới
                        </Button>
                    </Space>
                }
            />

            {errorMessage && (
                <Alert
                    className="dashboard-error"
                    type="error"
                    showIcon
                    message={errorMessage}
                    action={
                        <Button size="small" danger onClick={() => fetchDashboardData(dateRange)}>
                            Thử lại
                        </Button>
                    }
                />
            )}

            <StatsCards data={dashboardData} loading={loading} />

            <div style={{ marginBottom: '24px' }}>
                <PendingActions data={dashboardData?.pendingActions} />
            </div>

            <div style={{ marginBottom: '24px' }}>
                <RevenueChart data={dashboardData?.revenueChart} />
            </div>

            <Row gutter={[16, 16]}>
                <Col xs={24} xl={14}>
                    <TopStores data={dashboardData?.topStores} />
                </Col>
                <Col xs={24} xl={10}>
                    <StatusPieChart data={dashboardData?.bookingStatusStats} />
                </Col>
            </Row>
        </div>
    );
};

export default DashboardPage;