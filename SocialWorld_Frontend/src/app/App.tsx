import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { BrowserRouter, Route, Routes } from "react-router-dom";
import { AppLayout } from "../components/layout/AppLayout";
import { AuthLayout } from "../components/layout/AuthLayout";
import { AuthProvider } from "../features/auth/AuthProvider";
import { GuestOnly, RequireAuth } from "../features/auth/RouteGuards";
import { ChangePasswordPage, ForgotPasswordPage, ResetPasswordPage, VerifyEmailPage } from "../pages/AccountAccessPages";
import { AuthPage } from "../pages/AuthPage";
import { ExplorePage } from "../pages/ExplorePage";
import { MessagesPage } from "../pages/MessagesPage";
import { NotificationsPage } from "../pages/NotificationsPage";
import { FollowListPage } from "../pages/FollowListPage";
import { HealthPage } from "../pages/HealthPage";
import { HomePage } from "../pages/HomePage";
import { PersonPage } from "../pages/PersonPage";
import { PostDetailPage } from "../pages/PostDetailPage";
import { ProfilePage } from "../pages/ProfilePage";
import { SettingsPage } from "../pages/SettingsPage";
import { SavedPage } from "../pages/SavedPage";
import { SearchPage } from "../pages/SearchPage";
import { HashtagPage } from "../pages/HashtagPage";
import { StoriesPage } from "../pages/StoriesPage";
import { ReelsPage } from "../pages/ReelsPage";
import { ModerationReportsPage } from "../pages/ModerationReportsPage";
import { AdminDashboardPage } from "../pages/AdminDashboardPage";
import { NotFoundPage } from "../pages/NotFoundPage";
import { ErrorBoundary } from "./ErrorBoundary";
import { ThemeProvider } from "./ThemeProvider";
import "../styles/global.css";

const queryClient = new QueryClient({ defaultOptions: { queries: { refetchOnWindowFocus: false } } });

export function App() {
  return <ErrorBoundary><ThemeProvider><QueryClientProvider client={queryClient}><BrowserRouter><AuthProvider queryClient={queryClient}><Routes>
    <Route element={<AuthLayout />}>
      <Route path="login" element={<GuestOnly><AuthPage mode="login" /></GuestOnly>} />
      <Route path="register" element={<GuestOnly><AuthPage mode="register" /></GuestOnly>} />
      <Route path="forgot-password" element={<GuestOnly><ForgotPasswordPage /></GuestOnly>} />
      <Route path="reset-password" element={<ResetPasswordPage />} />
      <Route path="verify-email" element={<VerifyEmailPage />} />
    </Route>
    <Route element={<AppLayout />}>
      <Route path="health" element={<HealthPage />} />
    </Route>
    <Route element={<RequireAuth />}>
      <Route element={<AppLayout />}>
        <Route index element={<HomePage />} />
        <Route path="explore" element={<ExplorePage />} />
        <Route path="stories" element={<StoriesPage />} />
        <Route path="reels" element={<ReelsPage />} />
        <Route path="moderation/reports" element={<ModerationReportsPage />} />
        <Route path="admin" element={<AdminDashboardPage />} />
        <Route path="messages" element={<MessagesPage />} />
        <Route path="messages/:conversationId" element={<MessagesPage />} />
        <Route path="notifications" element={<NotificationsPage />} />
        <Route path="profile" element={<ProfilePage />} />
        <Route path="posts/:postId" element={<PostDetailPage />} />
        <Route path="people/:username" element={<PersonPage />} />
        <Route path="people/:username/followers" element={<FollowListPage kind="followers" />} />
        <Route path="people/:username/following" element={<FollowListPage kind="following" />} />
        <Route path="account/password" element={<ChangePasswordPage />} />
        <Route path="settings" element={<SettingsPage />} />
        <Route path="saved" element={<SavedPage />} />
        <Route path="search" element={<SearchPage />} />
        <Route path="hashtags/:tag" element={<HashtagPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Route>
  </Routes></AuthProvider></BrowserRouter></QueryClientProvider></ThemeProvider></ErrorBoundary>;
}
