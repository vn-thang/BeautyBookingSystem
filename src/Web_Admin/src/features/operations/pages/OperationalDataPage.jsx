import React, { useCallback, useEffect, useState } from 'react';
import { Alert, Button, DatePicker, Input, Select, Space, Table } from 'antd';
import { ReloadOutlined, SearchOutlined } from '@ant-design/icons';
import PageHeader from '../../../components/PageHeader';
import SectionCard from '../../../components/SectionCard';

const { RangePicker } = DatePicker;
const DEFAULT_PAGE_SIZE = 10;

const getPageData = (response) => {
  if (response?.success === false) {
    throw new Error(response.message || 'Không thể tải dữ liệu.');
  }

  const result = response?.data ?? response;
  return {
    items: Array.isArray(result?.items) ? result.items : [],
    totalCount: result?.totalCount ?? 0,
    totalPages: result?.totalPages ?? 0,
  };
};

const OperationalDataPage = ({
  title,
  loadPage,
  columns,
  statusOptions = [],
  actionFilter = false,
  dateRangeFilter = false,
  rowKey = 'id',
  renderActions,
  refreshToken,
}) => {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [pageIndex, setPageIndex] = useState(1);
  const [pageSize, setPageSize] = useState(DEFAULT_PAGE_SIZE);
  const [totalCount, setTotalCount] = useState(0);
  const [searchInput, setSearchInput] = useState('');
  const [actionInput, setActionInput] = useState('');
  const [filters, setFilters] = useState({
    searchTerm: '',
    status: undefined,
    action: '',
    dateRange: null,
  });

  const fetchPage = useCallback(async (nextPage, nextPageSize) => {
    setLoading(true);
    setError('');

    const params = {
      pageIndex: nextPage,
      pageSize: nextPageSize,
      ...(filters.searchTerm ? { searchTerm: filters.searchTerm } : {}),
      ...(filters.status ? { status: filters.status } : {}),
      ...(filters.action ? { action: filters.action } : {}),
      ...(filters.dateRange?.[0] ? { fromDate: filters.dateRange[0].startOf('day').toISOString() } : {}),
      ...(filters.dateRange?.[1] ? { toDate: filters.dateRange[1].endOf('day').toISOString() } : {}),
    };

    try {
      const page = getPageData(await loadPage(params));
      setItems(page.items);
      setTotalCount(page.totalCount);
      setPageIndex(nextPage);
      setPageSize(nextPageSize);
    } catch (fetchError) {
      setItems([]);
      setTotalCount(0);
      setError(fetchError?.response?.data?.message || fetchError.message || 'Không thể tải dữ liệu.');
    } finally {
      setLoading(false);
    }
  }, [filters, loadPage]);

  useEffect(() => {
    fetchPage(1, DEFAULT_PAGE_SIZE);
  }, [fetchPage, refreshToken]);

  const handleSearch = () => {
    setFilters((current) => ({
      ...current,
      searchTerm: searchInput.trim(),
      action: actionInput.trim(),
    }));
  };

  const handleReset = () => {
    setSearchInput('');
    setActionInput('');
    setFilters({ searchTerm: '', status: undefined, action: '', dateRange: null });
  };

  const tableColumns = renderActions
    ? [...columns, { title: 'Thao tác', key: 'actions', fixed: 'right', render: (_, record) => renderActions(record) }]
    : columns;

  return (
    <div style={{ width: '100%', minWidth: 0 }}>
      <PageHeader title={title} />
      <SectionCard>
        <Space size="middle" wrap style={{ display: 'flex', marginBottom: 20 }}>
          <Input
            allowClear
            value={searchInput}
            onChange={(event) => setSearchInput(event.target.value)}
            onPressEnter={handleSearch}
            placeholder="Tìm kiếm..."
            style={{ width: 280 }}
          />
          <Button type="primary" icon={<SearchOutlined />} onClick={handleSearch}>Tìm kiếm</Button>
          {statusOptions.length > 0 && (
            <Select
              allowClear
              placeholder="Trạng thái"
              options={statusOptions}
              value={filters.status}
              onChange={(status) => setFilters((current) => ({ ...current, status }))}
              style={{ width: 190 }}
            />
          )}
          {actionFilter && (
            <Input
              allowClear
              placeholder="Hành động"
              value={actionInput}
              onChange={(event) => setActionInput(event.target.value)}
              onPressEnter={handleSearch}
              style={{ width: 190 }}
            />
          )}
          {dateRangeFilter && (
            <RangePicker
              value={filters.dateRange}
              onChange={(dateRange) => setFilters((current) => ({ ...current, dateRange }))}
              placeholder={['Từ ngày', 'Đến ngày']}
              format="DD/MM/YYYY"
            />
          )}
          <Button icon={<ReloadOutlined />} onClick={handleReset}>Làm mới</Button>
        </Space>

        {error && (
          <Alert
            type="error"
            showIcon
            message="Không thể tải dữ liệu"
            description={error}
            action={<Button size="small" onClick={() => fetchPage(pageIndex, pageSize)}>Thử lại</Button>}
            style={{ marginBottom: 16 }}
          />
        )}

        <Table
          rowKey={rowKey}
          columns={tableColumns}
          dataSource={items}
          loading={loading}
          locale={{ emptyText: error ? 'Không có dữ liệu để hiển thị.' : 'Không tìm thấy dữ liệu.' }}
          scroll={{ x: 'max-content' }}
          pagination={{
            current: pageIndex,
            pageSize,
            total: totalCount,
            showSizeChanger: true,
            pageSizeOptions: [10, 20, 50, 100],
            showTotal: (total, range) => `Đang xem ${range[0]}-${range[1]} / Tổng số ${total} mục`,
          }}
          onChange={(pagination) => fetchPage(pagination.current, pagination.pageSize)}
        />
      </SectionCard>
    </div>
  );
};

export default OperationalDataPage;
