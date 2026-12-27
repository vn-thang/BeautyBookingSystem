import {
  DashboardOutlined,
  ShopOutlined,
  TeamOutlined,    
  AppstoreOutlined, 
  StarOutlined,     
  CalendarOutlined, 
  WalletOutlined,   
  SettingOutlined,  
  LogoutOutlined,
  HistoryOutlined,
  BankOutlined,
  AuditOutlined,
  BellOutlined,
  FileSearchOutlined
} from '@ant-design/icons';

export const adminMenuItems = [
  { key: '/dashboard', icon: <DashboardOutlined />, label: 'Tổng quan' },
  { key: '/stores', icon: <ShopOutlined />, label: 'Quản lý Cửa hàng' },
  { key: '/users', icon: <TeamOutlined />, label: 'Quản lý Người dùng' },
  { key: '/categories', icon: <AppstoreOutlined />, label: 'Danh mục Dịch vụ' },
  { key: '/reviews', icon: <StarOutlined />, label: 'Kiểm duyệt Đánh giá' },
  { key: '/bookings', icon: <CalendarOutlined />, label: 'Quản lý Lịch hẹn' },
 {
        key: 'finance',
        icon: <WalletOutlined />,
        label: 'Tài chính & Giao dịch',
        children: [
            {
                key: '/finance/transactions', 
                icon: <HistoryOutlined />,
                label: 'Lịch sử giao dịch',
            },
            {
                key: '/finance/withdrawals',
                icon: <BankOutlined />,
                label: 'Yêu cầu rút tiền',
            },
            {
                key: '/finance/reconciliation',
                icon: <AuditOutlined />,
                label: 'Đối soát thanh toán',
            },
            {
                key: '/finance/monthly-billing',
                icon: <HistoryOutlined />,
                label: 'Phí hàng tháng',
            },
        ],
    },
    {
        key: 'operations',
        icon: <SettingOutlined />,
        label: 'Giám sát vận hành',
        children: [
            {
                key: '/operations/notification-delivery',
                icon: <BellOutlined />,
                label: 'Gửi thông báo',
            },
            {
                key: '/operations/audit-logs',
                icon: <FileSearchOutlined />,
                label: 'Nhật ký quản trị',
            },
        ],
    },
 { 
    key: 'system-group',
    icon: <SettingOutlined />, 
    label: 'Cài đặt Hệ thống',
    children: [
      { key: '/settings/contents', label: 'Nội dung hệ thống' }, 
      {
          key: '/settings/configs', 
          label: 'Cấu hình Hệ thống' 
      }
    ]
  }
];