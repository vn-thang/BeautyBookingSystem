import dayjs from 'dayjs';

export const formatDateTime = (value) => (
  value ? dayjs(value).format('DD/MM/YYYY HH:mm') : '—'
);

export const formatMoney = (value) => (
  value === null || value === undefined ? '—' : `${Number(value).toLocaleString('vi-VN')} đ`
);
