import React, { useState } from 'react';
import { Empty, Radio } from 'antd';
import { AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer } from 'recharts';
import { LineChartOutlined } from '@ant-design/icons';
import SectionCard from '../../../components/SectionCard';

const RevenueChart = ({ data }) => {
    const [chartMode, setChartMode] = useState('revenue'); 

    const formattedData = data?.map(item => ({
        name: item.day ? `${item.day}/${item.month}` : `T${item.month}/${item.year}`,
        revenue: item.revenue || 0,
        commission: item.commission || 0 
    })) || [];

    const formatCurrency = (value) => {
        if (value >= 1000000000) return `${(value / 1000000000).toFixed(1)} tỷ`;
        if (value >= 1000000) return `${(value / 1000000).toFixed(1)} tr`;
        return Number(value || 0).toLocaleString('vi-VN');
    };

    const isRevenueMode = chartMode === 'revenue';
    const activeDataKey = isRevenueMode ? 'revenue' : 'commission';
    const activeColor = isRevenueMode ? '#7652B5' : '#168A68';
    const activeGradient = isRevenueMode ? 'colorRevenue' : 'colorCommission';
    const tooltipLabel = isRevenueMode ? 'Tổng giao dịch (GMV)' : 'Hoa hồng thực nhận';

    return (
        <SectionCard
            title="Doanh thu theo thời gian"
            icon={<LineChartOutlined style={{ color: '#7652B5' }} />}
            style={{ marginBottom: 16, height: '100%' }}
            extra={
                <Radio.Group
                    value={chartMode}
                    onChange={(e) => setChartMode(e.target.value)}
                    optionType="button"
                    buttonStyle="solid"
                    size="small"
                    aria-label="Chọn chỉ số biểu đồ"
                >
                    <Radio.Button value="revenue">GMV</Radio.Button>
                    <Radio.Button value="commission">Hoa hồng</Radio.Button>
                </Radio.Group>
            }
        >
            {formattedData.length === 0 ? (
                <Empty
                    className="dashboard-empty-chart"
                    description="Chưa có dữ liệu trong khoảng thời gian này"
                />
            ) : (
            <div className="dashboard-chart">
            <ResponsiveContainer width="100%" height={300}>
                <AreaChart data={formattedData} margin={{ top: 10, right: 10, left: 0, bottom: 0 }}>
                    <defs>
                        <linearGradient id="colorRevenue" x1="0" y1="0" x2="0" y2="1">
                            <stop offset="5%" stopColor="#7652B5" stopOpacity={0.3}/>
                            <stop offset="95%" stopColor="#7652B5" stopOpacity={0}/>
                        </linearGradient>
                        <linearGradient id="colorCommission" x1="0" y1="0" x2="0" y2="1">
                            <stop offset="5%" stopColor="#168A68" stopOpacity={0.3}/>
                            <stop offset="95%" stopColor="#168A68" stopOpacity={0}/>
                        </linearGradient>
                    </defs>
                    <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#f1f5f9" />
                    <XAxis 
                        dataKey="name" 
                        axisLine={false} 
                        tickLine={false} 
                        tick={{ fill: '#64748b', fontSize: 12 }} 
                        dy={10}
                        interval={Math.max(0, Math.ceil(formattedData.length / 8) - 1)}
                    />
                    <YAxis 
                        tickFormatter={formatCurrency} 
                        axisLine={false} 
                        tickLine={false} 
                        tick={{ fill: '#64748b', fontSize: 12 }}
                        dx={-10}
                    />
                    <Tooltip 
                        formatter={(value) => [`${Number(value || 0).toLocaleString('vi-VN')} ₫`, tooltipLabel]}
                        contentStyle={{ borderRadius: 10, border: '1px solid #E8E6ED', boxShadow: '0 8px 24px rgba(36,27,52,0.12)' }}
                    />
                    <Area 
                        type="monotone" 
                        dataKey={activeDataKey} 
                        stroke={activeColor} 
                        strokeWidth={3}
                        fillOpacity={1} 
                        fill={`url(#${activeGradient})`} 
                        activeDot={{ r: 6, strokeWidth: 0, stroke: activeColor }}
                    />
                </AreaChart>
            </ResponsiveContainer>
            </div>
            )}
        </SectionCard>
    );
};

export default RevenueChart;