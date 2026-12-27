import React, { useEffect, useMemo, useState } from 'react';
import {
  Avatar,
  Button,
  Drawer,
  Dropdown,
  Grid,
  Layout,
  Menu,
  message,
} from 'antd';
import {
  KeyOutlined,
  LogoutOutlined,
  MenuFoldOutlined,
  MenuOutlined,
  MenuUnfoldOutlined,
  UserOutlined,
} from '@ant-design/icons';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';

import { authApi } from '@/features/auth/api/authApi';
import ChangePasswordModal from '@/features/auth/components/ChangePasswordModal';
import { useAuth } from '@/features/auth/components/AuthContext';
import { adminMenuItems } from '@/config/menu.config';

const { Content, Footer, Header, Sider } = Layout;

const getMenuTitle = (items, pathname) => {
  for (const item of items) {
    if (item.key === pathname) return item.label;
    if (item.children) {
      const child = item.children.find((entry) => entry.key === pathname);
      if (child) return child.label;
    }
  }

  if (pathname.startsWith('/stores/')) return 'Chi tiết cửa hàng';
  if (pathname.startsWith('/users/')) return 'Chi tiết người dùng';
  return 'Tổng quan';
};

const AdminLayout = () => {
  const [collapsed, setCollapsed] = useState(false);
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [isPasswordModalOpen, setIsPasswordModalOpen] = useState(false);
  const navigate = useNavigate();
  const location = useLocation();
  const screens = Grid.useBreakpoint();
  const isMobile = !screens.lg;
  const { logout, user } = useAuth();

  useEffect(() => {
    setCollapsed(isMobile);
    setMobileMenuOpen(false);
  }, [isMobile]);

  const pageTitle = useMemo(
    () => getMenuTitle(adminMenuItems, location.pathname),
    [location.pathname],
  );

  const handleMenuClick = ({ key }) => {
    navigate(key);
    setMobileMenuOpen(false);
  };

  const handleUserMenuClick = async ({ key }) => {
    if (key === 'change_pwd') {
      setIsPasswordModalOpen(true);
      return;
    }

    if (key === 'logout') {
      try {
        await authApi.logout();
        message.success('Đã đăng xuất thành công!');
      } catch (error) {
        console.error('Lỗi đăng xuất:', error);
      } finally {
        logout();
      }
    }
  };

  const userMenu = {
    className: 'admin-account-menu',
    items: [
      {
        key: 'change_pwd',
        icon: <KeyOutlined />,
        label: 'Đổi mật khẩu',
      },
      {
        key: 'logout',
        danger: true,
        icon: <LogoutOutlined />,
        label: 'Đăng xuất',
      },
    ],
    onClick: handleUserMenuClick,
  };

  const renderSidebarContent = (isCollapsed = false) => (
    <>
      <div className={`admin-brand${isCollapsed ? ' is-collapsed' : ''}`}>
        {isCollapsed ? (
          <span className="admin-brand-mark">BB</span>
        ) : (
          <span><span className="admin-brand-mark">BEAUTY</span> BOOKING</span>
        )}
      </div>

      <Dropdown menu={userMenu} trigger={['click']} placement="bottomRight">
        <button className="admin-user-trigger" type="button" aria-label="Mở menu tài khoản">
          <Avatar
            src={user?.avatar}
            icon={!user?.avatar && <UserOutlined />}
            style={{ backgroundColor: '#7652B5', flexShrink: 0 }}
          >
            {user?.name?.charAt(0)?.toUpperCase()}
          </Avatar>
          {!isCollapsed && (
            <span className="admin-user-details">
              <span className="admin-user-name">{user?.name || user?.email || 'Quản trị viên'}</span>
              <span className="admin-user-role">Quản trị hệ thống</span>
            </span>
          )}
        </button>
      </Dropdown>

      <Menu
        className="admin-menu"
        theme="dark"
        mode="inline"
        items={adminMenuItems}
        onClick={handleMenuClick}
        selectedKeys={[location.pathname]}
      />
    </>
  );

  return (
    <Layout className="admin-shell">
      <Sider
        className={`admin-sider${collapsed ? ' is-collapsed' : ''}${isMobile ? ' admin-sider-desktop-hidden' : ''}`}
        collapsible
        collapsed={collapsed}
        onCollapse={setCollapsed}
        trigger={null}
        width={264}
        collapsedWidth={76}
      >
        {renderSidebarContent(collapsed)}
      </Sider>

      <Drawer
        className="admin-mobile-drawer"
        placement="left"
        size={280}
        open={mobileMenuOpen}
        onClose={() => setMobileMenuOpen(false)}
        title={null}
        styles={{
          section: { backgroundColor: 'var(--admin-sidebar)', color: '#fff' },
          header: { backgroundColor: 'var(--admin-sidebar)', borderBottomColor: 'rgba(255,255,255,0.08)' },
          body: { padding: 0, backgroundColor: 'var(--admin-sidebar)' },
          close: { color: '#fff' },
        }}
      >
        {renderSidebarContent(false)}
      </Drawer>

      <Layout
        className="admin-main"
        style={{ marginInlineStart: isMobile ? 0 : collapsed ? 76 : 264 }}
      >
        <Header className="admin-topbar">
          <div className="admin-topbar-leading">
            <Button
              type="text"
              aria-label={isMobile ? 'Mở menu điều hướng' : collapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
              icon={isMobile
                ? <MenuOutlined />
                : collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
              onClick={() => {
                if (isMobile) {
                  setMobileMenuOpen(true);
                } else {
                  setCollapsed((value) => !value);
                }
              }}
            />
            <h1 className="admin-topbar-title">{pageTitle}</h1>
          </div>
          <span className="admin-topbar-caption">BeautyBooking · Quản trị</span>
        </Header>

        <Content className="admin-content">
          <div className="admin-page-surface">
            <Outlet />
          </div>
        </Content>

        <Footer className="admin-footer">
          BeautyBooking Admin © {new Date().getFullYear()}
        </Footer>
      </Layout>

      <ChangePasswordModal
        open={isPasswordModalOpen}
        onClose={() => setIsPasswordModalOpen(false)}
      />
    </Layout>
  );
};

export default AdminLayout;
