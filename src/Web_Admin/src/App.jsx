import { BrowserRouter } from 'react-router-dom';
import { ConfigProvider } from 'antd'; 
import viVN from 'antd/locale/vi_VN'; 
import AppRoutes from '@/routes/AppRoutes';

function App() {
  return (
    <ConfigProvider
      locale={viVN}
      theme={{
        token: {
          colorPrimary: '#7652B5',
          colorPrimaryHover: '#624197',
          colorPrimaryActive: '#50347E',
          colorInfo: '#7652B5',
          colorSuccess: '#168A68',
          colorError: '#D84A5B',
          colorWarning: '#F59E0B',
          fontFamily: "-apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif",
          colorBgLayout: '#F6F5F8',
          colorBgContainer: '#FFFFFF',
          colorText: '#252338',
          colorTextSecondary: '#707083',
          colorBorder: '#E8E6ED',
          borderRadius: 10,
          controlHeight: 40,
          controlHeightLG: 46,
          primaryShadow: 'none',
        },
        components: {
          Table: {
            headerBg: '#F7F6F9',
            headerColor: '#5B5868',
            rowHoverBg: '#F8F6FB',
            borderColor: '#ECEAF0',
          },
          Button: {
            fontWeight: 600,
            controlHeight: 40,
            primaryShadow: 'none',
          },
          Card: {
            paddingLG: 20,
            borderRadiusLG: 16,
          },
          Modal: {
            borderRadiusLG: 16,
            titleFontSize: 18,
            titleColor: '#252338',
          },
          Input: {
            activeShadow: '0 0 0 3px rgba(118, 82, 181, 0.12)',
          },
        },
      }}
    >
      <BrowserRouter>
        <AppRoutes />
      </BrowserRouter>
    </ConfigProvider>
  );
}

export default App;