import React from 'react';
import { Button, Typography, Space } from 'antd';
import { ArrowLeftOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';

const { Title } = Typography;

const PageHeader = ({ title, showBack = false, extra }) => {
  const navigate = useNavigate();

  return (
    <div className="page-header">
      <Space size="middle">
        {showBack && (
          <Button
            type="default"
            aria-label="Quay lại"
            icon={<ArrowLeftOutlined />}
            onClick={() => navigate(-1)}
          />
        )}
        <Title level={3} className="page-header-title">
          {title}
        </Title>
      </Space>
      {extra && <div className="page-header-extra">{extra}</div>}
    </div>
  );
};

export default PageHeader;