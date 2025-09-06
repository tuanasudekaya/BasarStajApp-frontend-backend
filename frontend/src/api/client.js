import axios from 'axios';

export const api = axios.create({
  baseURL: 'https://localhost:7006', // Backend’in URL’i ve portu
  headers: {
    'Content-Type': 'application/json',
  },
});
