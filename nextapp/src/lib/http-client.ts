import axios, { AxiosInstance, AxiosRequestConfig, AxiosResponse } from "axios";
import https from "https";
import { AbpErrorResponse } from "@/types/abp";

/**
 * ABP HTTP Client
 * Handles API communication with ABP backend
 */
class AbpHttpClient {
  private axiosInstance: AxiosInstance;

  constructor() {
    this.axiosInstance = axios.create({
      baseURL: process.env.NEXT_PUBLIC_API_URL,
      headers: {
        "Content-Type": "application/json",
      },
      withCredentials: true,
      // Accept self-signed certificates in development
      httpsAgent: new https.Agent({
        rejectUnauthorized: process.env.NODE_ENV === "production",
      }),
    });

    this.setupInterceptors();
  }

  /**
   * Set the authorization token for API requests
   */
  setToken(token: string | null) {
    if (token) {
      this.axiosInstance.defaults.headers.common["Authorization"] = `Bearer ${token}`;
    } else {
      delete this.axiosInstance.defaults.headers.common["Authorization"];
    }
  }

  private setupInterceptors() {
    // Request interceptor
    this.axiosInstance.interceptors.request.use(
      (config) => {
        // Add tenant header if available
        if (typeof window !== "undefined") {
          const tenantId = localStorage.getItem("__tenant");
          if (tenantId) {
            config.headers["__tenant"] = tenantId;
          }
        }

        return config;
      },
      (error) => {
        return Promise.reject(error);
      }
    );

    // Response interceptor
    this.axiosInstance.interceptors.response.use(
      (response) => {
        return response;
      },
      (error) => {
        if (error.response) {
          const abpError = error.response.data as AbpErrorResponse;

          // Handle 401 Unauthorized
          if (error.response.status === 401) {
            if (typeof window !== "undefined") {
              localStorage.removeItem("access_token");
              window.location.href = "/api/auth/signin";
            }
          }

          // Handle 403 Forbidden
          if (error.response.status === 403) {
            console.error("Access denied:", abpError.error?.message);
          }

          // Handle validation errors
          if (abpError.error?.validationErrors) {
            console.error("Validation errors:", abpError.error.validationErrors);
          }
        }

        return Promise.reject(error);
      }
    );
  }

  async get<T = any>(url: string, config?: AxiosRequestConfig): Promise<T> {
    const response = await this.axiosInstance.get<T>(url, config);
    return response.data;
  }

  async post<T = any>(
    url: string,
    data?: any,
    config?: AxiosRequestConfig
  ): Promise<T> {
    const response = await this.axiosInstance.post<T>(url, data, config);
    return response.data;
  }

  async put<T = any>(
    url: string,
    data?: any,
    config?: AxiosRequestConfig
  ): Promise<T> {
    const response = await this.axiosInstance.put<T>(url, data, config);
    return response.data;
  }

  async delete<T = any>(url: string, config?: AxiosRequestConfig): Promise<T> {
    const response = await this.axiosInstance.delete<T>(url, config);
    return response.data;
  }

  async request<T = any>(config: AxiosRequestConfig): Promise<T> {
    const response = await this.axiosInstance.request<T>(config);
    return response.data;
  }

  getAxiosInstance(): AxiosInstance {
    return this.axiosInstance;
  }
}

// Export singleton instance
export const httpClient = new AbpHttpClient();
export default httpClient;
