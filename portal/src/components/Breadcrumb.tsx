import {
  Breadcrumb as FluentBreadcrumb,
  BreadcrumbItem,
  BreadcrumbButton,
  BreadcrumbDivider,
  makeStyles,
  tokens,
} from '@fluentui/react-components';

const useStyles = makeStyles({
  breadcrumb: {
    padding: `${tokens.spacingVerticalM} ${tokens.spacingHorizontalXXL}`,
    backgroundColor: tokens.colorNeutralBackground2,
    borderBottom: `${tokens.strokeWidthThin} solid ${tokens.colorNeutralStroke2}`,
  },
});

interface BreadcrumbProps {
  segments: string[];
}

export function Breadcrumb({ segments }: BreadcrumbProps) {
  const styles = useStyles();

  return (
    <div className={styles.breadcrumb}>
      <FluentBreadcrumb aria-label="Breadcrumb navigation" size="small">
        <BreadcrumbItem>
          <BreadcrumbButton current={segments.length === 0}>Home</BreadcrumbButton>
        </BreadcrumbItem>
        {segments.map((segment, i) => (
          <BreadcrumbItem key={segments.slice(0, i + 1).join('/')}>
            <BreadcrumbDivider />
            <BreadcrumbButton current={i === segments.length - 1}>
              {segment}
            </BreadcrumbButton>
          </BreadcrumbItem>
        ))}
      </FluentBreadcrumb>
    </div>
  );
}
