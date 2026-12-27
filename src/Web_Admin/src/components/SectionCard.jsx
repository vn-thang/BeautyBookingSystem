import React from 'react';
import { Card, Typography } from 'antd';

const { Text } = Typography;

const SectionCard = ({ title, icon, extra, children, style, titleColor = '#252338' }) => {
  return (
    <Card 
      className="section-card"
      style={{ 
        ...style 
      }}
      extra={extra}
      title={
        title ? (
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            {icon && <span style={{ fontSize: '20px' }}>{icon}</span>}
            <Text style={{ fontSize: '15px', fontWeight: 700, color: titleColor }}>{title}</Text>
          </div>
        ) : null
      }
    >
      {children}
    </Card>
  );
};

export default SectionCard;