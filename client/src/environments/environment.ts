// Production build. __API_URL__ is replaced by the GitHub Actions deploy workflow
// with the repository variable API_URL (e.g. https://employeehub-api.onrender.com).
export const environment = {
  production: true,
  apiUrl: '__API_URL__'
};
