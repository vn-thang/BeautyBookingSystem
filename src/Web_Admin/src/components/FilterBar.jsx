import React from 'react';
import { Input, Space } from 'antd';
import { SearchOutlined } from '@ant-design/icons';

const FilterBar = ({ 
  onSearch, 
  searchPlaceholder = 'Tìm kiếm...', 
  children 
}) => {
  return (
    <div className="filter-bar">
      <Space size="middle" wrap className="filter-bar-controls">
        {children}
      </Space>

      {onSearch && (
        <Input.Search 
          placeholder={searchPlaceholder} 
          allowClear
          enterButton={<SearchOutlined />}
          size="large"
          onSearch={onSearch} 
          className="filter-bar-search"
          style={{ width: '100%', maxWidth: '320px', minWidth: 'min(250px, 100%)' }}
        />
      )}
      
    </div>
  );
};

export default FilterBar;