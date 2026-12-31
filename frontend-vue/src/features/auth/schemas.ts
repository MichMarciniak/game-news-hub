import { zodResolver } from "@openvue/forms/resolvers/zod";
import z from "zod";

export const emailSchema = z
  .email({message: 'Invalid email'})
  .min(1, {message: 'Email is required.'})

export const usernameSchema = z
  .string()
  .min(3, {message: 'Mininum 3 characters.'})

export const passwordSchema = z
  .string()
  .min(15, {message: 'Minimum 15 characters'})

export const passwordNoCheck = z.
  string()
  .min(1, {message: 'Password is required'})

export const loginSchema = z.object({
  email: emailSchema,
  password: passwordNoCheck
})

export const registerSchema = z.object({
  username: usernameSchema,
  email: emailSchema,
  password: passwordSchema,
  confirmPassword: z.string().min(1, { message: 'Confirm password is required' })
}).refine((data) => data.password === data.confirmPassword, {
  message: "Passwords don't match",
  path: ["confirmPassword"]
})

export const resetPasswordRequestSchema = z.object({
  email: emailSchema
})

export const resetPasswordSchema = z.object({
  password: passwordSchema
})

export const changePasswordSchema = z.object({
  oldPassword: z.string().optional(),
  newPassword: passwordSchema,
  confirmPassword: z.string().min(1, { message: 'Confirm password is required' })
}).refine((data) => data.newPassword === data.confirmPassword, {
  message: "Passwords don't match",
  path: ["confirmPassword"]
})

export const loginResolver = zodResolver(loginSchema)
export const registerResolver = zodResolver(registerSchema)
export const resetPasswordRequestResolver = zodResolver(resetPasswordRequestSchema)
export const resetPasswordResolver = zodResolver(resetPasswordSchema)
export const changePasswordResolver = zodResolver(changePasswordSchema)
