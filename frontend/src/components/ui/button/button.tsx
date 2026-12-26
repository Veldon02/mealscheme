import { Button as BaseButton } from '@base-ui/react/button';
import styles from './button.module.css';

type ButtonProps = Omit<BaseButton.Props, 'className'>;

export function Button(props: ButtonProps) {
  return <BaseButton {...props} className={styles.button} />;
}
